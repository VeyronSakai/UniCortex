using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.CSharp
{
    internal sealed class CSharpReferencesHandler
    {
        private readonly GetCSharpReferencesUseCase _useCase;

        public CSharpReferencesHandler(GetCSharpReferencesUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers GET /csharp/references.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.CSharpReferences, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var paths = await _useCase.ExecuteAsync(cancellationToken);
            var json = JsonUtility.ToJson(new GetCSharpReferencesResponse(paths));
            await context.WriteResponseAsync(HttpStatusCodes.Ok, json);
        }
    }
}
