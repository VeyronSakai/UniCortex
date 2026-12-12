using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.UseCases
{
    [TestFixture]
    internal sealed class StartProfilerRecordingUseCaseTest
    {
        [Test]
        public void ExecuteAsync_StartsRecording_And_ReturnsTarget()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations { StartResult = ProfilerTargets.EditMode };
            var useCase = new StartProfilerRecordingUseCase(dispatcher, operations);

            // Act
            var target = useCase.ExecuteAsync(CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(ProfilerTargets.EditMode, target);
            CollectionAssert.AreEqual(new[] { "StartRecording" }, operations.Calls);
            Assert.AreEqual(1, dispatcher.CallCount);
        }
    }
}
