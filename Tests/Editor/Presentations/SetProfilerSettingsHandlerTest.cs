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
    internal sealed class SetProfilerSettingsHandlerTest
    {
        private static RequestRouter CreateRouter(SpyProfilerOperations operations, SpyCompilationPipeline pipeline)
        {
            var useCase = new SetProfilerSettingsUseCase(new FakeMainThreadDispatcher(), operations, pipeline);
            var router = new RequestRouter();
            new SetProfilerSettingsHandler(useCase).Register(router);
            return router;
        }

        [Test]
        public void HandleSettings_PassesOnlyTheFieldsGiven()
        {
            // Arrange
            var operations = new SpyProfilerOperations();
            var router = CreateRouter(operations, new SpyCompilationPipeline());
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerSettings,
                "{\"callStacks\":[\"GCAlloc\"],\"activateModules\":[\"Rendering\"]}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"domainReloading\":false", context.ResponseBody);
            Assert.IsNull(operations.LastDeepProfiling);
            CollectionAssert.AreEqual(new[] { "GCAlloc" }, operations.LastCallStacks);
            CollectionAssert.AreEqual(new[] { "Rendering" }, operations.LastActivateModules);
            Assert.IsNull(operations.LastDeactivateModules);
        }

        [Test]
        public void HandleSettings_WithEmptyCallStacks_TurnsCallStacksOff()
        {
            // Arrange
            var operations = new SpyProfilerOperations();
            var router = CreateRouter(operations, new SpyCompilationPipeline());
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerSettings,
                "{\"callStacks\":[]}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.IsNotNull(operations.LastCallStacks);
            CollectionAssert.IsEmpty(operations.LastCallStacks);
        }

        [Test]
        public void HandleSettings_WithDeepProfiling_ReportsDomainReload()
        {
            // Arrange
            var operations = new SpyProfilerOperations { ApplyResult = true };
            var pipeline = new SpyCompilationPipeline();
            var router = CreateRouter(operations, pipeline);
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerSettings,
                "{\"deepProfiling\":false}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"domainReloading\":true", context.ResponseBody);
            Assert.AreEqual(false, operations.LastDeepProfiling);
            Assert.AreEqual(1, pipeline.RequestScriptReloadCallCount);
        }

        [TestCase("")]
        [TestCase("{}")]
        public void HandleSettings_WithNothingToChange_Returns400(string body)
        {
            // Arrange
            var operations = new SpyProfilerOperations();
            var router = CreateRouter(operations, new SpyCompilationPipeline());
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerSettings, body);

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("Nothing to change", context.ResponseBody);
            CollectionAssert.IsEmpty(operations.Calls);
        }

        [Test]
        public void HandleSettings_WhenRefusedInPlayMode_Returns400WithMessage()
        {
            // Arrange
            var operations = new SpyProfilerOperations
            {
                ApplyException = new InvalidOperationException("Deep Profile cannot be changed in Play Mode")
            };
            var router = CreateRouter(operations, new SpyCompilationPipeline());
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerSettings,
                "{\"deepProfiling\":true}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("cannot be changed in Play Mode", context.ResponseBody);
        }

        [Test]
        public void HandleSettings_WithUnknownModule_Returns400WithMessage()
        {
            // Arrange
            var operations = new SpyProfilerOperations
            {
                ApplyException = new ArgumentException("Profiler module not found: 'Foo'. Modules: CPU Usage.")
            };
            var router = CreateRouter(operations, new SpyCompilationPipeline());
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ProfilerSettings,
                "{\"activateModules\":[\"Foo\"]}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("Profiler module not found: 'Foo'", context.ResponseBody);
        }
    }
}
