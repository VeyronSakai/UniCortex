using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.UseCases
{
    internal sealed class SetProfilerSettingsUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IProfilerOperations _operations;
        private readonly ICompilationPipeline _compilationPipeline;

        public SetProfilerSettingsUseCase(IMainThreadDispatcher dispatcher, IProfilerOperations operations,
            ICompilationPipeline compilationPipeline)
        {
            _dispatcher = dispatcher;
            _operations = operations;
            _compilationPipeline = compilationPipeline;
        }

        /// <summary>
        /// Changes the settings given in the request. Returns true when scripts are being reloaded to apply Deep
        /// Profile; the returned task then completes right before the domain reload starts.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// Nothing to change, an unknown call stack kind or module, or a module both activated and deactivated.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Deep Profile of the Editor is changed in Play Mode, or the Unity version is not supported.
        /// </exception>
        public async Task<bool> ExecuteAsync(SetProfilerSettingsRequest request,
            CancellationToken cancellationToken = default)
        {
            Validate(request);

            var reload = await _dispatcher.RunOnMainThreadAsync(() =>
            {
                var needsReload = _operations.ApplySettings(request.deepProfiling, request.callStacks,
                    request.activateModules, request.deactivateModules);
                return needsReload ? _compilationPipeline.RequestScriptReloadAsync() : null;
            }, cancellationToken);

            if (reload == null)
            {
                return false;
            }

            // The cancellation token is not used here, for the same reason as in RequestDomainReloadUseCase:
            // the server is only stopped for the domain reload, after this task has completed.
            await reload;
            return true;
        }

        /// <summary>
        /// Throws ArgumentException when nothing is to be changed, a call stack kind is unknown, or a module is
        /// both activated and deactivated.
        /// </summary>
        private static void Validate(SetProfilerSettingsRequest request)
        {
            if (request.deepProfiling == null && request.callStacks == null && request.activateModules == null &&
                request.deactivateModules == null)
            {
                throw new ArgumentException(
                    "Nothing to change. Give deepProfiling, callStacks, activateModules or deactivateModules.");
            }

            foreach (var kind in request.callStacks ?? Array.Empty<string>())
            {
                if (!ProfilerCallStackKinds.All.Contains(kind))
                {
                    throw new ArgumentException(
                        $"Unknown call stack kind: '{kind}'. Kinds: {string.Join(", ", ProfilerCallStackKinds.All)}.");
                }
            }

            var both = (request.activateModules ?? Array.Empty<string>())
                .Intersect(request.deactivateModules ?? Array.Empty<string>())
                .ToArray();
            if (both.Length > 0)
            {
                throw new ArgumentException(
                    $"Modules both activated and deactivated: {string.Join(", ", both.Select(name => $"'{name}'"))}.");
            }
        }
    }
}
