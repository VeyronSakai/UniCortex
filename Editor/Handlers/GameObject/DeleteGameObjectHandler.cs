using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.GameObject
{
    internal sealed class DeleteGameObjectHandler
    {
        private readonly DeleteGameObjectUseCase _useCase;

        public DeleteGameObjectHandler(DeleteGameObjectUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.GameObjectDelete, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<DeleteGameObjectRequest>();
            if (request == null || request.instanceId == 0)
            {
                await context.WriteBadRequestAsync("instanceId is required.");
                return;
            }

            await _useCase.ExecuteAsync(request.instanceId, cancellationToken);
            await context.WriteOkAsync(new DeleteGameObjectResponse(true));
        }
    }
}
