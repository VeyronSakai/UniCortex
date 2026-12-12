using System.Collections.Generic;
using System.Threading;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;
using NUnit.Framework;

namespace UniCortex.Editor.Tests.UseCases
{
    [TestFixture]
    internal sealed class GetGameObjectsUseCaseTest
    {
        [Test]
        public void ExecuteAsync_ReturnsResults_And_DispatchesToMainThread()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var ops = new SpyGameObjectOperations();
            ops.GetResult = new FindGameObjectsResponse(3, new List<GameObjectSearchResult>
            {
                new GameObjectSearchResult("Player", 100, true, "Untagged", 0, false, 0,
                    new List<string> { "Transform" }, "SampleScene", "World/Player")
            });
            var useCase = new GetGameObjectsUseCase(dispatcher, ops);

            // Act
            var result = useCase.ExecuteAsync("Player", 42, 1, false, CancellationToken.None)
                .GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(3, result.totalCount);
            Assert.AreEqual(1, result.gameObjects.Count);
            Assert.AreEqual("Player", result.gameObjects[0].name);
            Assert.AreEqual("Player", ops.LastGetQuery);
            Assert.AreEqual(42, ops.LastGetParentInstanceId);
            Assert.AreEqual(1, ops.LastGetMaxResults);
            Assert.IsFalse(ops.LastGetIncludeComponents);
            Assert.AreEqual(1, dispatcher.CallCount);
        }
    }
}
