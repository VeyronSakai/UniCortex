using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.GameObject
{
    internal sealed class DuplicateGameObjectHandler
    {
        private readonly DuplicateGameObjectUseCase _useCase;

        public DuplicateGameObjectHandler(DuplicateGameObjectUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.GameObjectDuplicate, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<DuplicateGameObjectRequest>();
            if (request == null || request.instanceId == 0)
            {
                await context.WriteBadRequestAsync("instanceId is required.");
                return;
            }

            var result = await _useCase.ExecuteAsync(request.instanceId, request.name, cancellationToken);
            await context.WriteOkAsync(result);
        }
    }
}
