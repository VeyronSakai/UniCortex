using System;
using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Handlers.Profiler;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.Presentations
{
    [TestFixture]
    internal sealed class StopProfilerRecordingHandlerTest
    {
        private static RequestRouter CreateRouter(SpyProfilerOperations operations)
        {
            var useCase = new StopProfilerRecordingUseCase(new FakeMainThreadDispatcher(), operations);
            var router = new RequestRouter();
            new StopProfilerRecordingHandler(useCase).Register(router);
            return router;
        }

        [TestCase("")]
        [TestCase("{}")]
        public void HandleStop_WithoutSavePath_Returns200_WithoutSaving(string body)
        {
            // Arrange
            var operations = new SpyProfilerOperations();
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerRecordingStop, body);

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"savedPath\":\"\"", context.ResponseBody);
            CollectionAssert.AreEqual(new[] { "StopRecording" }, operations.Calls);
        }

        [Test]
        public void HandleStop_WithSavePath_Returns200_WithSavedPath()
        {
            // Arrange
            var operations = new SpyProfilerOperations { SaveResult = "/project/Temp/capture.data" };
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerRecordingStop,
                "{\"savePath\":\"Temp/capture.data\"}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"savedPath\":\"/project/Temp/capture.data\"", context.ResponseBody);
            Assert.AreEqual("Temp/capture.data", operations.LastSavePath);
        }

        [Test]
        public void HandleStop_WithSavePathNotEndingWithData_Returns400_WithoutStopping()
        {
            // Arrange
            var operations = new SpyProfilerOperations();
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerRecordingStop,
                "{\"savePath\":\"capture.raw\"}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("savePath must end with .data", context.ResponseBody);
            CollectionAssert.IsEmpty(operations.Calls);
        }

        [Test]
        public void HandleStop_WhenNoFramesToSave_Returns400WithMessage()
        {
            // Arrange
            var operations = new SpyProfilerOperations
            {
                SaveException = new InvalidOperationException(ProfilerSummaryBuilder.NoFramesMessage)
            };
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerRecordingStop,
                "{\"savePath\":\"Temp/capture.data\"}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("No frames are recorded", context.ResponseBody);
        }
    }
}
