using System;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Infrastructures;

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
        public void Start_RejectsRequestsWithoutToken()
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
        public void Start_AcceptsRequestsWithToken()
        {
            // Arrange
            var called = false;
            _server = StartGuardedServerWithPingRoute(() => called = true);
            using var request = CreatePingRequest();

            // Act
            using var response = Task.Run(() => _client.SendAsync(request)).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.IsTrue(called);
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

        private HttpRequestMessage CreatePingRequest()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"{HttpListenerServer.GetUrl(_port)}{PingRoute}");
            request.Headers.Add(UniCortexHttpHeaders.Token, Token);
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
