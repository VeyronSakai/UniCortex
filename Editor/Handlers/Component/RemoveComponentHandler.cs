using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Component
{
    internal sealed class RemoveComponentHandler
    {
        private readonly RemoveComponentUseCase _useCase;

        public RemoveComponentHandler(RemoveComponentUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.ComponentRemove, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<RemoveComponentRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync("instanceId and componentType are required.");
                return;
            }


            if (request.instanceId == 0)
            {
                await context.WriteBadRequestAsync("instanceId is required.");
                return;
            }

            if (string.IsNullOrEmpty(request.componentType))
            {
                await context.WriteBadRequestAsync("componentType is required.");
                return;
            }

            if (string.IsNullOrEmpty(request.assemblyName))
            {
                await context.WriteBadRequestAsync("assemblyName is required.");
                return;
            }

            await _useCase.ExecuteAsync(request.instanceId, request.componentType, request.assemblyName,
                request.componentIndex, cancellationToken);
            await context.WriteOkAsync(new RemoveComponentResponse(true));
        }
    }
}
