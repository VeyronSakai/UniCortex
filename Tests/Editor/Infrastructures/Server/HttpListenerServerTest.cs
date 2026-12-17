using System;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Infrastructures;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class HttpListenerServerTest
    {
        private const string SlowRoute = "/test/slow";
        private const string PingRoute = "/test/ping";
        private const string Token = "test-token";

        private HttpListenerServer _server;
        private HttpClient _client;
        private int _port;

        [SetUp]
        public void SetUp()
        {
            _port = FindFreePort();
            _client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        }

        [TearDown]
        public void TearDown()
        {
            _server?.Stop();
            _client.Dispose();
        }

        [Test]
        public void Stop_LetsCancelledRequestRespondBeforeClosing()
        {
            // Arrange
            var handlerEntered = new ManualResetEventSlim();
            var router = new RequestRouter();
            router.Register(HttpMethodType.Get, SlowRoute, async (_, cancellationToken) =>
            {
                handlerEntered.Set();
                try
                {
                    await Task.Delay(Timeout.Infinite, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    // Simulate work between the cancellation and the error response,
                    // so that closing the listener right away would drop the connection.
                    await Task.Delay(200, CancellationToken.None);
                    throw;
                }
            });
            _server = new HttpListenerServer(router, _port);
            _server.Start();

            // Send from a thread-pool thread so that the continuation does not need the main thread.
            var responseTask = Task.Run(() => _client.GetAsync($"{HttpListenerServer.GetUrl(_port)}{SlowRoute}"));
            Assert.IsTrue(handlerEntered.Wait(TimeSpan.FromSeconds(5)), "The request did not reach the handler.");

            // Act
            _server.Stop();
            _server = null;

            // Assert
            using var response = responseTask.GetAwaiter().GetResult();
            Assert.AreEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        }

        [Test]
        public void Start_RejectsRequestsForAnotherHost()
        {
            // Arrange
            // DNS rebinding makes a web page send requests to the loopback address with the page's own host in Host.
            var called = false;
            _server = StartGuardedServerWithPingRoute(() => called = true);
            using var request = CreatePingRequest();
            request.Headers.Host = $"example.com:{_port}";

            // Act
            using var response = Task.Run(() => _client.SendAsync(request)).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.IsFalse(called);
        }

        [Test]
        public void Start_RejectsRequestsWithOriginHeader()
        {
            // Arrange
            var called = false;
            _server = StartGuardedServerWithPingRoute(() => called = true);
            using var request = CreatePingRequest();
            request.Headers.Add("Origin", "https://example.com");

            // Act
            using var response = Task.Run(() => _client.SendAsync(request)).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.IsFalse(called);
        }

        [Test]
        public void Start_RejectsRequestsWithoutSignature()
        {
            // Arrange
            var called = false;
            _server = StartGuardedServerWithPingRoute(() => called = true);
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{HttpListenerServer.GetUrl(_port)}{PingRoute}");

            // Act
            using var response = Task.Run(() => _client.SendAsync(request)).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.IsFalse(called);
        }

        [TestCase("OPTIONS")]
        [TestCase("HEAD")]
        [TestCase("PUT")]
        [TestCase("DELETE")]
        public void Start_Returns405AndAnswersNextRequest_WhenMethodIsNeitherGetNorPost(string method)
        {
            // Arrange
            // Any sender can choose the method, e.g. a browser with the OPTIONS of a CORS preflight; a request
            // without the token must not stop the server.
            var called = false;
            _server = StartGuardedServerWithPingRoute(() => called = true);
            using var unsupported = new HttpRequestMessage(new HttpMethod(method),
                $"{HttpListenerServer.GetUrl(_port)}{PingRoute}");
            using var request = CreatePingRequest();

            // Act
            using var rejected = Task.Run(() => _client.SendAsync(unsupported)).GetAwaiter().GetResult();
            using var response = Task.Run(() => _client.SendAsync(request)).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCode.MethodNotAllowed, rejected.StatusCode);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.IsTrue(called);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Start_AnswersNextRequest_WhileRejectedRequestStillSendsItsBody(bool sendsSignatureHeaders)
        {
            // Arrange
            // The server handles one request at a time, so a sender without the token must not be able to hold it
            // with a body that does not end: neither with headers that make the server check a signature, nor
            // without them.
            _server = StartGuardedServerWithPingRoute(() => { });
            using var slowSender = new TcpClient();
            slowSender.Connect(IPAddress.Loopback, _port);
            var headers = $"POST {PingRoute} HTTP/1.1\r\nHost: 127.0.0.1:{_port}\r\nContent-Length: 1000000\r\n";
            if (sendsSignatureHeaders)
            {
                headers += $"{UniCortexHttpHeaders.Nonce}: a\r\n{UniCortexHttpHeaders.Signature}: b\r\n" +
                           $"{UniCortexHttpHeaders.ContentSha256}: c\r\n";
            }

            var headerBytes = Encoding.ASCII.GetBytes(headers + "\r\n");
            var stream = slowSender.GetStream();
            stream.Write(headerBytes, 0, headerBytes.Length);
            using var stopSending = new CancellationTokenSource();
            var sending = Task.Run(() => SendBodySlowly(stream, stopSending.Token));
            using var request = CreatePingRequest();

            // Act
            var responseTask = Task.Run(() => _client.SendAsync(request));
            var answered = responseTask.Wait(TimeSpan.FromSeconds(3));
            stopSending.Cancel();
            sending.Wait();

            // Assert
            Assert.IsTrue(answered, "The server waited for the body of the rejected request.");
            using var response = responseTask.Result;
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }

        [Test]
        public void Start_AcceptsSignedRequestsAndSignsResponses()
        {
            // Arrange
            // The query is signed as sent, which the server reads from the raw request line.
            var called = false;
            _server = StartGuardedServerWithPingRoute(() => called = true);
            using var request = CreatePingRequest("?name=a%20b&path=Assets/x.prefab");

            // Act
            using var response = Task.Run(() => _client.SendAsync(request)).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.IsTrue(called);
            var body = Task.Run(() => response.Content.ReadAsByteArrayAsync()).GetAwaiter().GetResult();
            var nonce = string.Join(",", request.Headers.GetValues(UniCortexHttpHeaders.Nonce));
            Assert.AreEqual(UniCortexSignature.SignResponse(Token, nonce, 200, body),
                string.Join(",", response.Headers.GetValues(UniCortexHttpHeaders.Signature)));
        }

        [Test]
        public void Start_SignsErrorResponsesOfHandlers()
        {
            // Arrange
            // Clients pass on only signed responses, so an error that the server writes must be signed too.
            var router = new RequestRouter();
            router.Register(HttpMethodType.Get, PingRoute, (_, _) => throw new InvalidOperationException("boom"));
            _server = new HttpListenerServer(new RequestAccessGuard(router, Token), _port);
            _server.Start();
            using var request = CreatePingRequest();
            LogAssert.Expect(LogType.Error, new Regex("boom"));

            // Act
            using var response = Task.Run(() => _client.SendAsync(request)).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCode.InternalServerError, response.StatusCode);
            var body = Task.Run(() => response.Content.ReadAsByteArrayAsync()).GetAwaiter().GetResult();
            var nonce = string.Join(",", request.Headers.GetValues(UniCortexHttpHeaders.Nonce));
            Assert.AreEqual(UniCortexSignature.SignResponse(Token, nonce, 500, body),
                string.Join(",", response.Headers.GetValues(UniCortexHttpHeaders.Signature)));
        }

        private HttpListenerServer StartGuardedServerWithPingRoute(Action onRequest)
        {
            var router = new RequestRouter();
            router.Register(HttpMethodType.Get, PingRoute, (context, _) =>
            {
                onRequest();
                return context.WriteResponseAsync(HttpStatusCodes.Ok, "{}");
            });
            var server = new HttpListenerServer(new RequestAccessGuard(router, Token), _port);
            server.Start();
            return server;
        }

        private HttpRequestMessage CreatePingRequest(string query = "")
        {
            var request = new HttpRequestMessage(HttpMethod.Get,
                $"{HttpListenerServer.GetUrl(_port)}{PingRoute}{query}");
            var nonce = UniCortexSignature.CreateNonce();
            var bodyHash = UniCortexSignature.HashBody(Array.Empty<byte>());
            request.Headers.Add(UniCortexHttpHeaders.Nonce, nonce);
            request.Headers.Add(UniCortexHttpHeaders.Signature, UniCortexSignature.SignRequest(Token, nonce, "GET",
                request.RequestUri.PathAndQuery, bodyHash));
            request.Headers.Add(UniCortexHttpHeaders.ContentSha256, bodyHash);
            return request;
        }

        /// <summary>
        /// Sends one byte of a body every 50 ms until it is cancelled or the server closes the connection.
        /// </summary>
        private static void SendBodySlowly(NetworkStream stream, CancellationToken cancellationToken)
        {
            var oneByte = new byte[] { (byte)'x' };
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    stream.Write(oneByte, 0, 1);
                    Thread.Sleep(50);
                }
            }
            catch (System.IO.IOException)
            {
                // The server closed the connection.
            }
        }

        private static int FindFreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }
    }
}
