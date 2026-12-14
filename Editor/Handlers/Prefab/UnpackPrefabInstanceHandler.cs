using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Prefab
{
    internal sealed class UnpackPrefabInstanceHandler
    {
        private readonly UnpackPrefabInstanceUseCase _useCase;

        public UnpackPrefabInstanceHandler(UnpackPrefabInstanceUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.PrefabUnpack, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<UnpackPrefabInstanceRequest>();

            if (request == null || request.instanceId == 0)
            {
                await context.WriteBadRequestAsync("instanceId is required.");
                return;
            }

            // An unknown mode or a GameObject that is not the outermost root of a prefab instance throws
            // ArgumentException, which the router answers with 400.
            await _useCase.ExecuteAsync(request.instanceId, request.mode, cancellationToken);
            await context.WriteOkAsync(new UnpackPrefabInstanceResponse(true));
        }
    }
}
