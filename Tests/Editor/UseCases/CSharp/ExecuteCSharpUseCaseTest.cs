using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.UseCases
{
    [TestFixture]
    internal sealed class ExecuteCSharpUseCaseTest
    {
        [Test]
        public void ExecuteAsync_RunsAssembly_And_DispatchesToMainThread()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyCSharpScriptOperations();
            var useCase = new ExecuteCSharpUseCase(dispatcher, operations);
            var assembly = new byte[] { 1, 2, 3 };

            // Act
            var response = useCase.ExecuteAsync(assembly, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreSame(operations.ExecuteResponse, response);
            Assert.AreSame(assembly, operations.LastAssembly);
            Assert.AreEqual(1, operations.ExecuteCallCount);
            Assert.AreEqual(1, dispatcher.CallCount);
        }
    }
}
