using System.Collections.Generic;
using System.Threading;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Handlers.Scene;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;
using NUnit.Framework;

namespace UniCortex.Editor.Tests.Presentations
{
    [TestFixture]
    internal sealed class HierarchyHandlerTest
    {
        private SpyEditorSceneManager _sceneManager;
        private RequestRouter _router;

        [SetUp]
        public void SetUp()
        {
            _sceneManager = new SpyEditorSceneManager();
            _sceneManager.HierarchyResult = new GetHierarchyResponse(new List<SceneHierarchy>
            {
                new SceneHierarchy("SampleScene", "Assets/Scenes/SampleScene.unity", true,
                    new List<GameObjectNode>
                    {
                        new GameObjectNode("Main Camera", 100, new List<GameObjectNode>(), 2)
                    })
            });
            var handler = new HierarchyHandler(new GetHierarchyUseCase(new FakeMainThreadDispatcher(), _sceneManager));
            _router = new RequestRouter();
            handler.Register(_router);
        }

        private FakeRequestContext Send(params (string Name, string Value)[] parameters)
        {
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.Hierarchy);
            foreach (var (name, value) in parameters)
            {
                context.SetQueryParameter(name, value);
            }

            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();
            return context;
        }

        [Test]
        public void HandleHierarchy_Returns200WithHierarchy()
        {
            // Act
            var context = Send();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"scenes\":[{\"sceneName\":\"SampleScene\"", context.ResponseBody);
            StringAssert.Contains("\"isActive\":true", context.ResponseBody);
            StringAssert.Contains("Main Camera", context.ResponseBody);
            StringAssert.Contains("\"childCount\":2", context.ResponseBody);
            Assert.AreEqual(1, _sceneManager.GetHierarchyCallCount);
            Assert.IsNull(_sceneManager.LastGetHierarchyParentInstanceId);
            Assert.IsNull(_sceneManager.LastGetHierarchyDepth);
        }

        [Test]
        public void HandleHierarchy_WithParentAndDepth_PassesThemToSceneManager()
        {
            // Act
            var context = Send(("parentInstanceId", "-42"), ("depth", "0"));

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual(-42, _sceneManager.LastGetHierarchyParentInstanceId);
            Assert.AreEqual(0, _sceneManager.LastGetHierarchyDepth);
        }

        [TestCase("parentInstanceId", "abc")]
        [TestCase("depth", "-1")]
        [TestCase("depth", "x")]
        public void HandleHierarchy_WithInvalidOption_Returns400(string name, string value)
        {
            // Act
            var context = Send((name, value));

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains(name, context.ResponseBody);
            Assert.AreEqual(0, _sceneManager.GetHierarchyCallCount);
        }
    }
}
