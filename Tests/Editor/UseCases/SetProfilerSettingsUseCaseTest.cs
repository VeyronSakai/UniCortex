using System;
using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.UseCases
{
    [TestFixture]
    internal sealed class SetProfilerSettingsUseCaseTest
    {
        [Test]
        public void ExecuteAsync_PassesSettings_And_DoesNotReload_WhenNotNeeded()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations { ApplyResult = false };
            var pipeline = new SpyCompilationPipeline();
            var useCase = new SetProfilerSettingsUseCase(dispatcher, operations, pipeline);
            var request = new SetProfilerSettingsRequest
            {
                deepProfiling = false,
                callStacks = new[] { ProfilerCallStackKinds.GCAlloc },
                activateModules = new[] { "Rendering" },
                deactivateModules = new[] { "Audio" }
            };

            // Act
            var reloading = useCase.ExecuteAsync(request, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.IsFalse(reloading);
            Assert.AreEqual(false, operations.LastDeepProfiling);
            CollectionAssert.AreEqual(request.callStacks, operations.LastCallStacks);
            CollectionAssert.AreEqual(request.activateModules, operations.LastActivateModules);
            CollectionAssert.AreEqual(request.deactivateModules, operations.LastDeactivateModules);
            Assert.AreEqual(1, dispatcher.CallCount);
            Assert.AreEqual(0, pipeline.RequestScriptReloadCallCount);
        }

        [Test]
        public void ExecuteAsync_ReloadsScripts_WhenDeepProfileNeedsIt()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations { ApplyResult = true };
            var pipeline = new SpyCompilationPipeline();
            var useCase = new SetProfilerSettingsUseCase(dispatcher, operations, pipeline);
            var request = new SetProfilerSettingsRequest { deepProfiling = true };

            // Act
            var reloading = useCase.ExecuteAsync(request, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.IsTrue(reloading);
            Assert.AreEqual(1, pipeline.RequestScriptReloadCallCount);
        }

        [Test]
        public void ExecuteAsync_WithEmptyCallStacks_PassesThemToTurnCallStacksOff()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations();
            var useCase = new SetProfilerSettingsUseCase(dispatcher, operations, new SpyCompilationPipeline());
            var request = new SetProfilerSettingsRequest { callStacks = Array.Empty<string>() };

            // Act
            useCase.ExecuteAsync(request, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            CollectionAssert.IsEmpty(operations.LastCallStacks);
            Assert.IsNull(operations.LastDeepProfiling);
            Assert.IsNull(operations.LastActivateModules);
        }

        [Test]
        public void ExecuteAsync_WithNothingToChange_ThrowsWithoutDispatching()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations();
            var useCase = new SetProfilerSettingsUseCase(dispatcher, operations, new SpyCompilationPipeline());

            // Act
            var ex = Assert.Throws<ArgumentException>(() =>
                useCase.ExecuteAsync(new SetProfilerSettingsRequest(), CancellationToken.None)
                    .GetAwaiter().GetResult());

            // Assert
            StringAssert.Contains("Nothing to change", ex.Message);
            Assert.AreEqual(0, dispatcher.CallCount);
        }

        [Test]
        public void ExecuteAsync_WithUnknownCallStackKind_ThrowsWithoutDispatching()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations();
            var useCase = new SetProfilerSettingsUseCase(dispatcher, operations, new SpyCompilationPipeline());
            var request = new SetProfilerSettingsRequest { callStacks = new[] { "GC.Alloc" } };

            // Act
            var ex = Assert.Throws<ArgumentException>(() =>
                useCase.ExecuteAsync(request, CancellationToken.None).GetAwaiter().GetResult());

            // Assert
            StringAssert.Contains("Unknown call stack kind: 'GC.Alloc'", ex.Message);
            StringAssert.Contains(ProfilerCallStackKinds.GCAlloc, ex.Message);
            Assert.AreEqual(0, dispatcher.CallCount);
        }

        [Test]
        public void ExecuteAsync_WithModuleBothActivatedAndDeactivated_ThrowsWithoutDispatching()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations();
            var useCase = new SetProfilerSettingsUseCase(dispatcher, operations, new SpyCompilationPipeline());
            var request = new SetProfilerSettingsRequest
            {
                activateModules = new[] { "Rendering", "Memory" },
                deactivateModules = new[] { "Memory" }
            };

            // Act
            var ex = Assert.Throws<ArgumentException>(() =>
                useCase.ExecuteAsync(request, CancellationToken.None).GetAwaiter().GetResult());

            // Assert
            StringAssert.Contains("'Memory'", ex.Message);
            Assert.AreEqual(0, dispatcher.CallCount);
        }

        [Test]
        public void ExecuteAsync_WhenApplyIsRefused_DoesNotReload()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations
            {
                ApplyException = new InvalidOperationException("Deep Profile cannot be changed in Play Mode")
            };
            var pipeline = new SpyCompilationPipeline();
            var useCase = new SetProfilerSettingsUseCase(dispatcher, operations, pipeline);
            var request = new SetProfilerSettingsRequest { deepProfiling = true };

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                useCase.ExecuteAsync(request, CancellationToken.None).GetAwaiter().GetResult());

            // Assert
            Assert.AreEqual(0, pipeline.RequestScriptReloadCallCount);
        }
    }
}
