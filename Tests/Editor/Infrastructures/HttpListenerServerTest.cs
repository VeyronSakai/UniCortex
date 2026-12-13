using System;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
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
            request.Headers.Add(UniCortexHttpHeaders.Nonce, nonce);
            request.Headers.Add(UniCortexHttpHeaders.Signature, UniCortexSignature.SignRequest(Token, nonce, "GET",
                request.RequestUri.PathAndQuery, Array.Empty<byte>()));
            return request;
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
