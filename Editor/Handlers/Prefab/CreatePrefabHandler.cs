using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Prefab
{
    internal sealed class CreatePrefabHandler
    {
        private readonly CreatePrefabUseCase _useCase;

        public CreatePrefabHandler(CreatePrefabUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.PrefabCreate, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<CreatePrefabRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync("instanceId and assetPath are required.");
                return;
            }


            if (request.instanceId == 0)
            {
                await context.WriteBadRequestAsync("instanceId is required.");
                return;
            }

            if (string.IsNullOrEmpty(request.assetPath))
            {
                await context.WriteBadRequestAsync("assetPath is required.");
                return;
            }

            var result = await _useCase.ExecuteAsync(request.instanceId, request.assetPath, request.connect,
                cancellationToken);
            await context.WriteOkAsync(result);
        }
    }
}
