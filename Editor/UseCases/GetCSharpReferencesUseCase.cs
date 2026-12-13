using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    internal sealed class GetCSharpReferencesUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly ICSharpScriptOperations _operations;

        public GetCSharpReferencesUseCase(IMainThreadDispatcher dispatcher, ICSharpScriptOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        public async Task<List<string>> ExecuteAsync(CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(() => _operations.GetReferencePaths(), cancellationToken);
        }
    }
}
