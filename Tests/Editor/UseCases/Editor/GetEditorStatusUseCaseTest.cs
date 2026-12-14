using System.Threading;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;
using NUnit.Framework;

namespace UniCortex.Editor.Tests.UseCases
{
    [TestFixture]
    internal sealed class GetEditorStatusUseCaseTest
    {
        [Test]
        public void ExecuteAsync_WhenPlayingAndPaused_ReturnsCorrectStatus()
        {
            var dispatcher = new FakeMainThreadDispatcher();
            var editorApplication = new SpyEditorApplication { IsPlaying = true, IsPaused = true };
            var useCase = new GetEditorStatusUseCase(dispatcher, editorApplication,
                new FakeDomainReloadDurations());

            var result = useCase.ExecuteAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.IsTrue(result.isPlaying);
            Assert.IsTrue(result.isPaused);
            Assert.AreEqual(1, dispatcher.CallCount);
        }

        [Test]
        public void ExecuteAsync_WhenNotPlayingAndNotPaused_ReturnsCorrectStatus()
        {
            var dispatcher = new FakeMainThreadDispatcher();
            var editorApplication = new SpyEditorApplication();
            var useCase = new GetEditorStatusUseCase(dispatcher, editorApplication,
                new FakeDomainReloadDurations());

            var result = useCase.ExecuteAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.IsFalse(result.isPlaying);
            Assert.IsFalse(result.isPaused);
            Assert.AreEqual(1, dispatcher.CallCount);
        }

        [Test]
        public void ExecuteAsync_WhileEnteringPlayMode_ReturnsThatItWillPlay()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var editorApplication = new SpyEditorApplication { IsPlayingOrWillChangePlaymode = true };
            var useCase = new GetEditorStatusUseCase(dispatcher, editorApplication,
                new FakeDomainReloadDurations());

            // Act
            var result = useCase.ExecuteAsync(CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.IsFalse(result.isPlaying);
            Assert.IsTrue(result.isPlayingOrWillChangePlaymode);
        }

        [Test]
        public void ExecuteAsync_ReturnsDomainReloadDurations()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var durations = new FakeDomainReloadDurations { LastMilliseconds = 12_000, FastestMilliseconds = 900 };
            var useCase = new GetEditorStatusUseCase(dispatcher, new SpyEditorApplication(), durations);

            // Act
            var result = useCase.ExecuteAsync(CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(12_000, result.lastDomainReloadMilliseconds);
            Assert.AreEqual(900, result.fastestDomainReloadMilliseconds);
        }
    }
}
