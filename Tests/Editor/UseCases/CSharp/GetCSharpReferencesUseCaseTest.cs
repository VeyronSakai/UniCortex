using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.UseCases
{
    [TestFixture]
    internal sealed class GetCSharpReferencesUseCaseTest
    {
        [Test]
        public void ExecuteAsync_ReturnsReferencePaths_WithoutWaitingForMainThread()
        {
            // Arrange
            var operations = new SpyCSharpScriptOperations();
            var useCase = new GetCSharpReferencesUseCase(operations);

            // Act
            var task = useCase.ExecuteAsync(CancellationToken.None);

            // Assert
            // Already completed: nothing was queued for a later update of the Editor.
            Assert.IsTrue(task.IsCompleted);
            Assert.AreEqual(operations.ReferencePaths, task.Result);
            Assert.AreEqual(1, operations.GetReferencePathsCallCount);
        }

        [Test]
        public void ExecuteAsync_ReturnsCanceledTask_WhenAlreadyCancelled()
        {
            // Arrange
            var operations = new SpyCSharpScriptOperations();
            var useCase = new GetCSharpReferencesUseCase(operations);
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            // Act
            var task = useCase.ExecuteAsync(cts.Token);

            // Assert
            Assert.IsTrue(task.IsCanceled);
            Assert.AreEqual(0, operations.GetReferencePathsCallCount);
        }
    }
}
