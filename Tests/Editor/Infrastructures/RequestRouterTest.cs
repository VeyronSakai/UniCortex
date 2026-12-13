using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.Tests.TestDoubles;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class RequestRouterTest
    {
        private const string Route = "/test/throw";

        [Test]
        public void HandleRequestAsync_Returns500WithExceptionTypeAndMessage_WhenHandlerThrows()
        {
            // Arrange
            var router = new RequestRouter();
            router.Register(HttpMethodType.Post, Route,
                (_, _) => throw new InvalidOperationException("Failed to save the scene."));
            var context = new FakeRequestContext(HttpMethodType.Post, Route);
            LogAssert.Expect(LogType.Error,
                new Regex(Regex.Escape($"{HttpMethodType.Post} {Route} failed: System.InvalidOperationException")));

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.InternalServerError, context.ResponseStatusCode);
            StringAssert.Contains("Internal server error: InvalidOperationException: Failed to save the scene.",
                context.ResponseBody);
        }

        [Test]
        public void HandleRequestAsync_Returns403WithoutCallingHandler_WhenRequestHasOriginHeader()
        {
            // Arrange
            var router = new RequestRouter();
            var called = false;
            router.Register(HttpMethodType.Post, Route, (_, _) =>
            {
                called = true;
                return Task.CompletedTask;
            });
            var context = new FakeRequestContext(HttpMethodType.Post, Route);
            context.SetHeader("Origin", "https://example.com");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Forbidden, context.ResponseStatusCode);
            StringAssert.Contains("Origin header", context.ResponseBody);
            Assert.IsFalse(called);
        }

        [Test]
        public void HandleRequestAsync_Returns400WithMessage_WhenHandlerThrowsArgumentException()
        {
            // Arrange
            var router = new RequestRouter();
            router.Register(HttpMethodType.Post, Route,
                (_, _) => Task.FromException(new ArgumentException("GameObject not found.")));
            var context = new FakeRequestContext(HttpMethodType.Post, Route);

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("Invalid request: GameObject not found.", context.ResponseBody);
        }
    }
}
