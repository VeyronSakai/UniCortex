using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.Tests.TestDoubles;
using UnityEngine;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class RequestAccessGuardTest
    {
        private const string Route = "/test/route";
        private const string Token = "test-token";
        private const string Body = "{\"name\":\"x\"}";
        private const string ResponseBody = "{\"result\":\"ok\"}";

        private readonly List<string> _warnings = new();
        private RequestAccessGuard _guard;
        private int _calls;

        [SetUp]
        public void SetUp()
        {
            _calls = 0;
            _guard = new RequestAccessGuard(new RequestRouter(), Token);
            _guard.Register(HttpMethodType.Post, Route, (context, _) =>
            {
                _calls++;
                return context.WriteResponseAsync(HttpStatusCodes.Ok, ResponseBody);
            });
        }

        [Test]
        public void HandleRequestAsync_PassesRequestToRouterAndSignsResponse_WhenSignatureIsValid()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, Route, Body);
            const string nonce = "nonce-1";
            Sign(context, Token, nonce, "POST", Route, Body);

            // Act
            _guard.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual(1, _calls);
            Assert.AreEqual(UniCortexSignature.SignResponse(Token, nonce, HttpStatusCodes.Ok,
                Encoding.UTF8.GetBytes(ResponseBody)), context.ResponseSignature);
        }

        [TestCase(null, "POST", Route, Body)]
        [TestCase("wrong-token", "POST", Route, Body)]
        [TestCase(Token, "GET", Route, Body)]
        [TestCase(Token, "POST", "/menu-item/execute", Body)]
        [TestCase(Token, "POST", Route, "{\"name\":\"y\"}")]
        public void HandleRequestAsync_Returns401WithoutCallingRouter_WhenSignatureIsMissingOrDoesNotMatch(
            string token, string signedMethod, string signedPath, string signedBody)
        {
            // Arrange
            // A signature made without the token, or for another request, e.g. one captured while another process
            // held the port.
            var context = new FakeRequestContext(HttpMethodType.Post, Route, Body);
            if (token != null)
            {
                Sign(context, token, "nonce-1", signedMethod, signedPath, signedBody);
            }

            // Act
            _guard.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Unauthorized, context.ResponseStatusCode);
            StringAssert.Contains(UniCortexHttpHeaders.Signature, context.ResponseBody);
            Assert.IsNull(context.ResponseSignature);
            Assert.AreEqual(0, _calls);
        }

        [Test]
        public void HandleRequestAsync_Returns401WithoutReadingBody_WhenSignatureDoesNotMatch()
        {
            // Arrange
            // The server handles one request at a time, so a sender without the token must not be able to make it
            // wait for a body.
            var context = new FakeRequestContext(HttpMethodType.Post, Route, Body);
            Sign(context, "wrong-token", "nonce-1", "POST", Route, Body);

            // Act
            _guard.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Unauthorized, context.ResponseStatusCode);
            Assert.IsFalse(context.IsBodyRead);
        }

        [Test]
        public void HandleRequestAsync_Returns401WithoutCallingRouter_WhenBodyHashHeaderIsMissing()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, Route, Body);
            Sign(context, Token, "nonce-1", "POST", Route, Body);
            context.SetHeader(UniCortexHttpHeaders.ContentSha256, null);

            // Act
            _guard.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Unauthorized, context.ResponseStatusCode);
            Assert.IsFalse(context.IsBodyRead);
            Assert.AreEqual(0, _calls);
        }

        [Test]
        public void HandleRequestAsync_Returns401WithoutCallingRouter_WhenNonceWasAcceptedBefore()
        {
            // Arrange
            // A process that captured a request sends it again.
            var first = new FakeRequestContext(HttpMethodType.Post, Route, Body);
            Sign(first, Token, "nonce-1", "POST", Route, Body);
            _guard.HandleRequestAsync(first, CancellationToken.None).GetAwaiter().GetResult();
            var replay = new FakeRequestContext(HttpMethodType.Post, Route, Body);
            Sign(replay, Token, "nonce-1", "POST", Route, Body);

            // Act
            _guard.HandleRequestAsync(replay, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Unauthorized, replay.ResponseStatusCode);
            Assert.IsFalse(replay.IsBodyRead);
            Assert.AreEqual(1, _calls);
        }

        [Test]
        public void HandleRequestAsync_Returns403WithoutCallingRouter_WhenRequestHasOriginHeader()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, Route, Body);
            Sign(context, Token, "nonce-1", "POST", Route, Body);
            context.SetHeader("Origin", "https://example.com");

            // Act
            _guard.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Forbidden, context.ResponseStatusCode);
            StringAssert.Contains("Origin header", context.ResponseBody);
            Assert.AreEqual(0, _calls);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void HandleRequestAsync_LogsRejectionWithoutPath_WhenRequestIsRejected(bool hasOriginHeader)
        {
            // Arrange
            // A sender without the token chooses the path, and the agent reads the Console.
            const string path = "/text-chosen-by-the-sender";
            var context = new FakeRequestContext(HttpMethodType.Post, path, Body);
            if (hasOriginHeader)
            {
                context.SetHeader("Origin", "https://example.com");
            }

            _warnings.Clear();
            Application.logMessageReceived += CollectWarning;

            // Act
            try
            {
                _guard.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();
            }
            finally
            {
                Application.logMessageReceived -= CollectWarning;
            }

            // Assert
            Assert.AreEqual(1, _warnings.Count);
            StringAssert.DoesNotContain(path, _warnings[0]);
        }

        [TestCase(true, typeof(HttpListenerException))]
        [TestCase(false, typeof(IOException))]
        [TestCase(false, typeof(ObjectDisposedException))]
        public void HandleRequestAsync_DoesNotThrow_WhenRejectionCannotBeWritten(bool hasOriginHeader,
            Type exceptionType)
        {
            // Arrange
            // The sender has reset the connection before the rejection is written.
            var context = new FakeRequestContext(HttpMethodType.Post, Route, Body);
            if (hasOriginHeader)
            {
                context.SetHeader("Origin", "https://example.com");
            }

            context.WriteResponseException = exceptionType == typeof(ObjectDisposedException)
                ? new ObjectDisposedException("response")
                : (Exception)Activator.CreateInstance(exceptionType);

            // Act & Assert
            Assert.DoesNotThrow(() => _guard.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult());
            Assert.AreEqual(0, _calls);
        }

        [TestCase(null)]
        [TestCase("")]
        public void Constructor_ThrowsArgumentException_WhenTokenIsEmpty(string token)
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => new RequestAccessGuard(new RequestRouter(), token));
        }

        private void CollectWarning(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Warning)
            {
                _warnings.Add(condition);
            }
        }

        private static void Sign(FakeRequestContext context, string token, string nonce, string method, string path,
            string body)
        {
            var bodyHash = UniCortexSignature.HashBody(Encoding.UTF8.GetBytes(body));
            context.SetHeader(UniCortexHttpHeaders.Nonce, nonce);
            context.SetHeader(UniCortexHttpHeaders.Signature,
                UniCortexSignature.SignRequest(token, nonce, method, path, bodyHash));
            context.SetHeader(UniCortexHttpHeaders.ContentSha256, bodyHash);
        }
    }
}
