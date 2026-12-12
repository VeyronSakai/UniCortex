using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.Tests.TestDoubles
{
    internal sealed class SpyCompilationPipeline : ICompilationPipeline
    {
        public int RequestScriptCompilationCallCount { get; private set; }

        // Result of the requested compilation: true when the domain is about to be reloaded,
        // false when the compilation failed.
        public bool CompilationSucceeds { get; set; } = true;

        /// <summary>
        /// Number of calls to <see cref="RequestScriptReloadAsync"/>.
        /// </summary>
        public int RequestScriptReloadCallCount { get; private set; }

        public Task<bool> RequestScriptCompilationAsync()
        {
            RequestScriptCompilationCallCount++;
            return Task.FromResult(CompilationSucceeds);
        }

        /// <inheritdoc />
        public Task RequestScriptReloadAsync()
        {
            RequestScriptReloadCallCount++;
            return Task.CompletedTask;
        }
    }
}
