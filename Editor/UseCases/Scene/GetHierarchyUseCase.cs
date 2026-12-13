using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.UseCases
{
    internal sealed class GetHierarchyUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IEditorSceneManager _sceneManager;

        public GetHierarchyUseCase(IMainThreadDispatcher dispatcher, IEditorSceneManager sceneManager)
        {
            _dispatcher = dispatcher;
            _sceneManager = sceneManager;
        }

        /// <summary>
        /// Gets the GameObject tree on the main thread, optionally only the subtree of parentInstanceId and down to
        /// depth levels.
        /// </summary>
        public async Task<GetHierarchyResponse> ExecuteAsync(int? parentInstanceId, int? depth,
            CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(() => _sceneManager.GetHierarchy(parentInstanceId, depth),
                cancellationToken);
        }
    }
}
