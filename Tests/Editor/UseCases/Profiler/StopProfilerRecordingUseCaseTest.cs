using System;
using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.UseCases
{
    [TestFixture]
    internal sealed class StopProfilerRecordingUseCaseTest
    {
        [TestCase(null)]
        [TestCase("")]
        public void ExecuteAsync_WithoutSavePath_StopsWithoutSaving(string savePath)
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations();
            var useCase = new StopProfilerRecordingUseCase(dispatcher, operations);

            // Act
            var savedPath = useCase.ExecuteAsync(savePath, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual("", savedPath);
            CollectionAssert.AreEqual(new[] { "StopRecording" }, operations.Calls);
            Assert.AreEqual(1, dispatcher.CallCount);
        }

        [TestCase("Temp/capture.data")]
        [TestCase("Temp/CAPTURE.DATA")]
        public void ExecuteAsync_WithSavePath_StopsThenSaves_And_ReturnsSavedPath(string savePath)
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations { SaveResult = "/project/Temp/capture.data" };
            var useCase = new StopProfilerRecordingUseCase(dispatcher, operations);

            // Act
            var savedPath = useCase.ExecuteAsync(savePath, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual("/project/Temp/capture.data", savedPath);
            CollectionAssert.AreEqual(new[] { "ResolveSavePath", "StopRecording", "SaveRecordedFrames" },
                operations.Calls);
            Assert.AreEqual(savePath, operations.LastSavePath);
            Assert.AreEqual(1, dispatcher.CallCount);
        }

        [TestCase("capture.raw")]
        [TestCase("capture")]
        public void ExecuteAsync_WithSavePathNotEndingWithData_ThrowsWithoutStopping(string savePath)
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations();
            var useCase = new StopProfilerRecordingUseCase(dispatcher, operations);

            // Act
            var ex = Assert.Throws<ArgumentException>(() =>
                useCase.ExecuteAsync(savePath, CancellationToken.None).GetAwaiter().GetResult());

            // Assert
            StringAssert.Contains("savePath must end with .data", ex.Message);
            CollectionAssert.IsEmpty(operations.Calls);
            Assert.AreEqual(0, dispatcher.CallCount);
        }

        [Test]
        public void ExecuteAsync_WithSavePathOutsideProject_ThrowsWithoutStopping()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations
            {
                ResolveException = new ArgumentException("savePath must be inside the project folder")
            };
            var useCase = new StopProfilerRecordingUseCase(dispatcher, operations);

            // Act
            var ex = Assert.Throws<ArgumentException>(() =>
                useCase.ExecuteAsync("../capture.data", CancellationToken.None).GetAwaiter().GetResult());

            // Assert
            StringAssert.Contains("inside the project folder", ex.Message);
            CollectionAssert.AreEqual(new[] { "ResolveSavePath" }, operations.Calls);
        }
    }
}
