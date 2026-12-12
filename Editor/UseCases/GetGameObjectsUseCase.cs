using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.UseCases
{
    internal sealed class GetGameObjectsUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IGameObjectOperations _operations;

        public GetGameObjectsUseCase(IMainThreadDispatcher dispatcher, IGameObjectOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Finds GameObjects with the Hierarchy search syntax on the main thread.
        /// </summary>
        public async Task<FindGameObjectsResponse> ExecuteAsync(string query, int? parentInstanceId, int? maxResults,
            bool includeComponents, CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.Get(query, parentInstanceId, maxResults, includeComponents), cancellationToken);
        }
    }
}
