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
        public void ExecuteAsync_ReturnsReferencePaths_And_DispatchesToMainThread()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyCSharpScriptOperations();
            var useCase = new GetCSharpReferencesUseCase(dispatcher, operations);

            // Act
            var paths = useCase.ExecuteAsync(CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(operations.ReferencePaths, paths);
            Assert.AreEqual(1, operations.GetReferencePathsCallCount);
            Assert.AreEqual(1, dispatcher.CallCount);
        }
    }
}
