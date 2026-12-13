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
    internal sealed class StartProfilerRecordingHandlerTest
    {
        private static RequestRouter CreateRouter(SpyProfilerOperations operations)
        {
            var useCase = new StartProfilerRecordingUseCase(new FakeMainThreadDispatcher(), operations);
            var router = new RequestRouter();
            new StartProfilerRecordingHandler(useCase).Register(router);
            return router;
        }

        [Test]
        public void HandleStart_Returns200_WithTarget()
        {
            // Arrange
            var operations = new SpyProfilerOperations { StartResult = ProfilerTargets.EditMode };
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerRecordingStart, "{}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"target\":\"EditMode\"", context.ResponseBody);
            CollectionAssert.AreEqual(new[] { "StartRecording" }, operations.Calls);
        }

        [Test]
        public void HandleStart_WhenNotSupported_Returns400WithMessage()
        {
            // Arrange
            var operations = new SpyProfilerOperations
            {
                StartException = new InvalidOperationException("ProfilerWindow.SetRecordingEnabled not found.")
            };
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerRecordingStart, "{}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("SetRecordingEnabled not found", context.ResponseBody);
        }
    }
}
