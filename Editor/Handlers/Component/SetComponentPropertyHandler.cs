using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Component
{
    internal sealed class SetComponentPropertyHandler
    {
        private readonly SetComponentPropertyUseCase _useCase;

        public SetComponentPropertyHandler(SetComponentPropertyUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.ComponentSetProperty, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<SetComponentPropertyRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync("instanceId, componentType, propertyPath, and value are required.");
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

            if (string.IsNullOrEmpty(request.propertyPath))
            {
                await context.WriteBadRequestAsync("propertyPath is required.");
                return;
            }

            if (request.value == null)
            {
                await context.WriteBadRequestAsync("value is required.");
                return;
            }

            // An out-of-range componentIndex throws ArgumentException, which the router answers with 400.
            await _useCase.ExecuteAsync(request.instanceId, request.componentType, request.assemblyName,
                request.componentIndex, request.propertyPath, request.value, cancellationToken);
            await context.WriteOkAsync(new SetComponentPropertyResponse(true));
        }
    }
}
