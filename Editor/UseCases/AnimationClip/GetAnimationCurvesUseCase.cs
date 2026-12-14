using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.UseCases
{
    internal sealed class GetAnimationCurvesUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAnimationClipOperations _operations;

        public GetAnimationCurvesUseCase(IMainThreadDispatcher dispatcher, IAnimationClipOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Gets the clip settings and its float curves on the main thread, optionally only the curves of a path and a
        /// property, and without their keys.
        /// </summary>
        public async Task<GetAnimationCurvesResponse> ExecuteAsync(string assetPath, string animatorRelativePath,
            string propertyName, bool includeKeys, CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.GetCurves(assetPath, animatorRelativePath, propertyName, includeKeys),
                cancellationToken);
        }
    }
}
