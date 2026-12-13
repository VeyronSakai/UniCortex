using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.UseCases
{
    internal sealed class ExecuteCSharpUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly ICSharpScriptOperations _operations;

        public ExecuteCSharpUseCase(IMainThreadDispatcher dispatcher, ICSharpScriptOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Loads the compiled assembly and runs its code on the main thread.
        /// </summary>
        public async Task<ExecuteCSharpResponse> ExecuteAsync(byte[] assembly,
            CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(() => _operations.Execute(assembly), cancellationToken);
        }
    }
}
