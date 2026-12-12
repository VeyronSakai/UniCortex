using System;
using System.Collections.Generic;
using System.Threading;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Handlers.GameObject;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;
using NUnit.Framework;

namespace UniCortex.Editor.Tests.Presentations
{
    [TestFixture]
    internal sealed class GetGameObjectsHandlerTest
    {
        private SpyGameObjectOperations _ops;
        private RequestRouter _router;

        [SetUp]
        public void SetUp()
        {
            _ops = new SpyGameObjectOperations();
            var handler = new GetGameObjectsHandler(new GetGameObjectsUseCase(new FakeMainThreadDispatcher(), _ops));
            _router = new RequestRouter();
            handler.Register(_router);
        }

        private FakeRequestContext Send(params (string Name, string Value)[] parameters)
        {
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.GameObjects);
            foreach (var (name, value) in parameters)
            {
                context.SetQueryParameter(name, value);
            }

            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();
            return context;
        }

        [Test]
        public void HandleGet_Returns200_WithResults()
        {
            // Arrange
            _ops.GetResult = new FindGameObjectsResponse(1, new List<GameObjectSearchResult>
            {
                new GameObjectSearchResult("Player", 100, true, "Untagged", 0, false, 0,
                    new List<string> { "Transform" }, "SampleScene", "World/Player")
            });

            // Act
            var context = Send(("query", "Player"));

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"totalCount\":1", context.ResponseBody);
            StringAssert.Contains("\"sceneName\":\"SampleScene\"", context.ResponseBody);
            StringAssert.Contains("\"path\":\"World/Player\"", context.ResponseBody);
            Assert.AreEqual("Player", _ops.LastGetQuery);
            Assert.IsNull(_ops.LastGetParentInstanceId);
            Assert.IsNull(_ops.LastGetMaxResults);
            Assert.IsTrue(_ops.LastGetIncludeComponents);
        }

        [Test]
        public void HandleGet_WithOptions_PassesThemToOperations()
        {
            // Act
            var context = Send(("query", "t:Button"), ("parentInstanceId", "-42"), ("maxResults", "0"),
                ("includeComponents", "false"));

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual(-42, _ops.LastGetParentInstanceId);
            Assert.AreEqual(0, _ops.LastGetMaxResults);
            Assert.IsFalse(_ops.LastGetIncludeComponents);
        }

        [TestCase("parentInstanceId", "abc")]
        [TestCase("maxResults", "1.5")]
        [TestCase("maxResults", "-1")]
        [TestCase("includeComponents", "no")]
        public void HandleGet_WithInvalidOption_Returns400(string name, string value)
        {
            // Act
            var context = Send(("query", "Player"), (name, value));

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains(name, context.ResponseBody);
            Assert.AreEqual(0, _ops.GetCallCount);
        }

        [Test]
        public void HandleGet_WhenParentIsNotFound_Returns400()
        {
            // Arrange
            _ops.GetException = new ArgumentException("Parent GameObject with instanceId 7 not found.");

            // Act
            var context = Send(("query", "Player"), ("parentInstanceId", "7"));

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("not found", context.ResponseBody);
        }
    }
}
