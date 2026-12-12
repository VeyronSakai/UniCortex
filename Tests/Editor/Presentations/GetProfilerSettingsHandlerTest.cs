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
    internal sealed class GetProfilerSettingsHandlerTest
    {
        [Test]
        public void HandleSettings_ReturnsSettings()
        {
            // Arrange
            var operations = new SpyProfilerOperations
            {
                SettingsResult = new GetProfilerSettingsResponse
                {
                    isRecording = true,
                    target = ProfilerTargets.PlayMode,
                    deepProfiling = true,
                    callStacks = new[] { ProfilerCallStackKinds.GCAlloc },
                    modules = new[] { new ProfilerModuleEntry { name = "Rendering", active = true } }
                }
            };
            var useCase = new GetProfilerSettingsUseCase(new FakeMainThreadDispatcher(), operations);
            var router = new RequestRouter();
            new GetProfilerSettingsHandler(useCase).Register(router);
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.ProfilerSettings);

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"deepProfiling\":true", context.ResponseBody);
            StringAssert.Contains("\"callStacks\":[\"GCAlloc\"]", context.ResponseBody);
            StringAssert.Contains("{\"name\":\"Rendering\",\"active\":true}", context.ResponseBody);
        }
    }
}
