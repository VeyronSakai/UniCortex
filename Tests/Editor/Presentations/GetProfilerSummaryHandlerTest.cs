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
    internal sealed class GetProfilerSummaryHandlerTest
    {
        private static RequestRouter CreateRouter(SpyProfilerOperations operations)
        {
            var useCase = new GetProfilerSummaryUseCase(new FakeMainThreadDispatcher(), operations);
            var router = new RequestRouter();
            new GetProfilerSummaryHandler(useCase).Register(router);
            return router;
        }

        [Test]
        public void HandleSummary_WithoutParameters_UsesDefaults_And_ReturnsSummary()
        {
            // Arrange
            var operations = new SpyProfilerOperations
            {
                SummaryResult = new GetProfilerSummaryResponse
                {
                    frameCount = 300,
                    markers = new[] { new ProfilerMarkerEntry { name = "Camera.Render", calls = 300 } }
                }
            };
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.ProfilerSummary);

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"frameCount\":300", context.ResponseBody);
            StringAssert.Contains("\"name\":\"Camera.Render\"", context.ResponseBody);
            Assert.AreEqual(10, operations.LastMarkerCount);
            Assert.AreEqual(GetProfilerSummaryRequest.MainThreadName, operations.LastThreadName);
            CollectionAssert.IsEmpty(operations.LastCounterNames);
            Assert.AreEqual(10, operations.LastCallStackCount);
        }

        [Test]
        public void HandleSummary_PassesParameters()
        {
            // Arrange
            var operations = new SpyProfilerOperations();
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.ProfilerSummary);
            context.SetQueryParameter("markerCount", "3");
            context.SetQueryParameter("threadName", "Job.Worker 0");
            context.SetQueryParameter("counters", " Batches Count, GPU Frame Time,,Batches Count");
            context.SetQueryParameter("callStackCount", "0");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual(3, operations.LastMarkerCount);
            Assert.AreEqual("Job.Worker 0", operations.LastThreadName);
            CollectionAssert.AreEqual(new[] { "Batches Count", "GPU Frame Time" }, operations.LastCounterNames);
            Assert.AreEqual(0, operations.LastCallStackCount);
        }

        [TestCase("markerCount", "abc", "markerCount must be an integer")]
        [TestCase("markerCount", "0", "markerCount must be 1 or more")]
        [TestCase("callStackCount", "abc", "callStackCount must be an integer")]
        [TestCase("callStackCount", "-1", "callStackCount must be 0 or more")]
        public void HandleSummary_WithInvalidCount_Returns400_WithoutReading(string name, string value,
            string expectedMessage)
        {
            // Arrange
            var operations = new SpyProfilerOperations();
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.ProfilerSummary);
            context.SetQueryParameter(name, value);

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains(expectedMessage, context.ResponseBody);
            CollectionAssert.IsEmpty(operations.Calls);
        }

        [Test]
        public void HandleSummary_WhenNoFrames_Returns400WithMessage()
        {
            // Arrange
            var operations = new SpyProfilerOperations
            {
                SummaryException = new InvalidOperationException(ProfilerSummaryBuilder.NoFramesMessage)
            };
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.ProfilerSummary);

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("No frames are recorded", context.ResponseBody);
        }

        [Test]
        public void HandleSummary_WhenThreadIsNotRecorded_Returns400WithMessage()
        {
            // Arrange
            var operations = new SpyProfilerOperations
            {
                SummaryException = new ArgumentException("Thread 'Foo' is not recorded. Recorded threads: Main Thread.")
            };
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.ProfilerSummary);
            context.SetQueryParameter("threadName", "Foo");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("Recorded threads: Main Thread", context.ResponseBody);
        }
    }
}
