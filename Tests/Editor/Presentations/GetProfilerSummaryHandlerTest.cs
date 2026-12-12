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
        public void HandleSummary_WithoutMarkerCount_UsesTen_And_ReturnsSummary()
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
        }

        [Test]
        public void HandleSummary_PassesMarkerCount()
        {
            // Arrange
            var operations = new SpyProfilerOperations();
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.ProfilerSummary);
            context.SetQueryParameter("markerCount", "3");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual(3, operations.LastMarkerCount);
        }

        [TestCase("abc", "markerCount must be an integer")]
        [TestCase("0", "markerCount must be 1 or more")]
        public void HandleSummary_WithInvalidMarkerCount_Returns400_WithoutReading(string markerCount,
            string expectedMessage)
        {
            // Arrange
            var operations = new SpyProfilerOperations();
            var router = CreateRouter(operations);
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.ProfilerSummary);
            context.SetQueryParameter("markerCount", markerCount);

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
    }
}
