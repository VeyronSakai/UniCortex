using System;
using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.Tests.TestDoubles;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class RequestAccessGuardTest
    {
        private const string Route = "/test/route";
        private const string Token = "test-token";

        private RequestAccessGuard _guard;
        private bool _called;

        [SetUp]
        public void SetUp()
        {
            _called = false;
            _guard = new RequestAccessGuard(new RequestRouter(), Token);
            _guard.Register(HttpMethodType.Post, Route, (context, _) =>
            {
                _called = true;
                return context.WriteResponseAsync(HttpStatusCodes.Ok, "{}");
            });
        }

        [Test]
        public void HandleRequestAsync_PassesRequestToRouter_WhenTokenMatches()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, Route);
            context.SetHeader(UniCortexHttpHeaders.Token, Token);

            // Act
            _guard.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.IsTrue(_called);
        }

        [TestCase(null)]
        [TestCase("wrong-token")]
        [TestCase("test-tokem")]
        public void HandleRequestAsync_Returns401WithoutCallingRouter_WhenTokenIsMissingOrWrong(string token)
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, Route);
            if (token != null)
            {
                context.SetHeader(UniCortexHttpHeaders.Token, token);
            }

            // Act
            _guard.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Unauthorized, context.ResponseStatusCode);
            StringAssert.Contains(UniCortexHttpHeaders.Token, context.ResponseBody);
            Assert.IsFalse(_called);
        }

        [Test]
        public void HandleRequestAsync_Returns403WithoutCallingRouter_WhenRequestHasOriginHeader()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, Route);
            context.SetHeader(UniCortexHttpHeaders.Token, Token);
            context.SetHeader("Origin", "https://example.com");

            // Act
            _guard.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Forbidden, context.ResponseStatusCode);
            StringAssert.Contains("Origin header", context.ResponseBody);
            Assert.IsFalse(_called);
        }

        [TestCase(null)]
        [TestCase("")]
        public void Constructor_ThrowsArgumentException_WhenTokenIsEmpty(string token)
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => new RequestAccessGuard(new RequestRouter(), token));
        }
    }
}
