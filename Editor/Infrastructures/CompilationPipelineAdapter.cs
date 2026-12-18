using System;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UnityEditor;
using UnityEditor.Compilation;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// All members run on the main thread: RequestScriptCompilationAsync is called through the dispatcher,
    /// the compilation events are raised there, and NotifyBeforeAssemblyReload is called from beforeAssemblyReload.
    /// </summary>
    internal sealed class CompilationPipelineAdapter : ICompilationPipeline
    {
        /// <summary>
        /// Completed with false when the requested compilation fails, or with true just before the domain reload
        /// that follows a successful one.
        /// </summary>
        private TaskCompletionSource<bool> _pendingCompilationSource;

        /// <summary>
        /// Completed when the domain reload requested by <see cref="RequestScriptReloadAsync"/> is about to start.
        /// </summary>
        private TaskCompletionSource<bool> _pendingReloadSource;
        private bool _hasCompileErrors;
        private readonly Func<bool> _isCompiling;
        private readonly Action _requestScriptCompilation;

        public CompilationPipelineAdapter()
            : this(() => EditorApplication.isCompiling, () => CompilationPipeline.RequestScriptCompilation())
        {
        }

        /// <summary>
        /// For tests, which cannot start a compilation: isCompiling stands for EditorApplication.isCompiling and
        /// requestScriptCompilation for CompilationPipeline.RequestScriptCompilation.
        /// </summary>
        internal CompilationPipelineAdapter(Func<bool> isCompiling, Action requestScriptCompilation)
        {
            _isCompiling = isCompiling;
            _requestScriptCompilation = requestScriptCompilation;


            // Event subscriptions are discarded by a domain reload, so they live as long as this domain.
            // Compile errors are only reported per assembly (assemblyCompilationFinished), which is raised several
            // times in one compilation, so errors are recorded there and the result is decided once in
            // compilationFinished. EditorUtility.scriptCompilationFailed cannot be used instead: it still holds
            // the result of the previous compilation when compilationFinished is raised.
            CompilationPipeline.compilationStarted += OnCompilationStarted;
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompilationFinished;
            CompilationPipeline.compilationFinished += OnCompilationFinished;
        }

        public Task<bool> RequestScriptCompilationAsync()
        {
            // RunContinuationsAsynchronously: the continuation writes the HTTP response, which must not run
            // synchronously on the main thread inside the compilation events or beforeAssemblyReload.
            _pendingCompilationSource ??=
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            // A compilation that is already running (e.g. started by an asset database refresh just before) is
            // waited for instead of requesting another one. RequestScriptCompilation cancels the running build, and
            // when that comes after the build's compiler has finished, Unity (2022.3) never leaves the compilation:
            // the build succeeds, but the task that writes its profile is started with the cancelled token, and
            // EditorCompilation.TickCompilationPipeline throws TaskCanceledException from waiting for it on every
            // tick, before it clears the compilation. The domain is then never reloaded and the Editor has to be
            // restarted.
            if (!_isCompiling())
            {
                _requestScriptCompilation();
            }

            return _pendingCompilationSource.Task;
        }

        /// <inheritdoc />
        public Task RequestScriptReloadAsync()
        {
            // RunContinuationsAsynchronously for the same reason as in RequestScriptCompilationAsync.
            _pendingReloadSource ??=
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            EditorUtility.RequestScriptReload();
            return _pendingReloadSource.Task;
        }

        /// <summary>
        /// Called before the server stops for a domain reload, so that a pending request learns that the
        /// compilation succeeded and can respond before the server closes.
        /// </summary>
        public void NotifyBeforeAssemblyReload()
        {
            CompletePendingCompilation(true);
            _pendingReloadSource?.TrySetResult(true);
            _pendingReloadSource = null;
        }

        private void OnCompilationStarted(object context)
        {
            _hasCompileErrors = false;
        }

        private void OnAssemblyCompilationFinished(string assemblyPath, CompilerMessage[] messages)
        {
            if (_hasCompileErrors)
            {
                return;
            }

            foreach (var message in messages)
            {
                if (message.type == CompilerMessageType.Error)
                {
                    _hasCompileErrors = true;
                    return;
                }
            }
        }

        private void OnCompilationFinished(object context)
        {
            // A successful compilation is followed by a domain reload, reported by NotifyBeforeAssemblyReload.
            if (_hasCompileErrors)
            {
                CompletePendingCompilation(false);
            }
        }

        private void CompletePendingCompilation(bool succeeded)
        {
            _pendingCompilationSource?.TrySetResult(succeeded);
            _pendingCompilationSource = null;
        }
    }
}
