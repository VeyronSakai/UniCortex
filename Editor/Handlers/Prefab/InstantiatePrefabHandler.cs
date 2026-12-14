using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Prefab
{
    internal sealed class InstantiatePrefabHandler
    {
        private readonly InstantiatePrefabUseCase _useCase;

        public InstantiatePrefabHandler(InstantiatePrefabUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.PrefabInstantiate, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<InstantiatePrefabRequest>();
            if (request == null || string.IsNullOrEmpty(request.assetPath))
            {
                await context.WriteBadRequestAsync("assetPath is required.");
                return;
            }

            var result = await _useCase.ExecuteAsync(request.assetPath, cancellationToken);
            await context.WriteOkAsync(result);
        }
    }
}
