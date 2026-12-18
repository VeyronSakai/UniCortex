using NUnit.Framework;
using UniCortex.Editor.Infrastructures;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class CompilationPipelineAdapterTest
    {
        [Test]
        public void RequestScriptCompilationAsync_RequestsCompilation_WhenNotCompiling()
        {
            // Arrange
            var requestCount = 0;
            var adapter = new CompilationPipelineAdapter(() => false, () => requestCount++);

            // Act
            var task = adapter.RequestScriptCompilationAsync();

            // Assert
            Assert.AreEqual(1, requestCount);
            Assert.IsFalse(task.IsCompleted);
        }

        [Test]
        public void RequestScriptCompilationAsync_WaitsForRunningCompilation_WithoutRequestingAnother()
        {
            // Arrange
            var requestCount = 0;
            var adapter = new CompilationPipelineAdapter(() => true, () => requestCount++);

            // Act
            var task = adapter.RequestScriptCompilationAsync();
            var completedBeforeReload = task.IsCompleted;
            adapter.NotifyBeforeAssemblyReload();

            // Assert
            Assert.AreEqual(0, requestCount);
            Assert.IsFalse(completedBeforeReload);
            Assert.IsTrue(task.Result);
        }
    }
}
