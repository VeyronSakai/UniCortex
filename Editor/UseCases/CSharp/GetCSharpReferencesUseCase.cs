using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    internal sealed class GetCSharpReferencesUseCase
    {
        private readonly ICSharpScriptOperations _operations;

        public GetCSharpReferencesUseCase(ICSharpScriptOperations operations)
        {
            _operations = operations;
        }

        /// <summary>
        /// Returns the paths of the assembly files loaded in the Editor, to compile code against.
        /// Runs on the calling thread instead of the main thread: listing the loaded assemblies calls no Unity API,
        /// and a request that waits for the main thread waits for the Editor's next update, which comes only about
        /// five times a second while the Editor is in the background. Every /csharp/execute follows this request, so
        /// the wait would be paid twice for each code that is run.
        /// </summary>
        public Task<List<string>> ExecuteAsync(CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return Task.FromCanceled<List<string>>(cancellationToken);
            }

            return Task.FromResult(_operations.GetReferencePaths());
        }
    }
}
