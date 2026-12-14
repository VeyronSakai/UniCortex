using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Component
{
    internal sealed class ComponentPropertiesHandler
    {
        private readonly GetComponentPropertiesUseCase _useCase;

        public ComponentPropertiesHandler(GetComponentPropertiesUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.ComponentProperties, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var instanceIdParam = context.GetQueryParameter("instanceId");
            if (string.IsNullOrEmpty(instanceIdParam) || !int.TryParse(instanceIdParam, out var instanceId))
            {
                await context.WriteBadRequestAsync("instanceId query parameter is required.");
                return;
            }

            var componentType = context.GetQueryParameter("componentType");
            if (string.IsNullOrEmpty(componentType))
            {
                await context.WriteBadRequestAsync("componentType query parameter is required.");
                return;
            }

            var assemblyName = context.GetQueryParameter("assemblyName");
            if (string.IsNullOrEmpty(assemblyName))
            {
                await context.WriteBadRequestAsync("assemblyName query parameter is required.");
                return;
            }

            var componentIndex = 0;
            var componentIndexParam = context.GetQueryParameter("componentIndex");
            if (!string.IsNullOrEmpty(componentIndexParam) && int.TryParse(componentIndexParam, out var parsed))
            {
                componentIndex = parsed;
            }

            // Without depth, every level of arrays and nested serializable values is listed.
            int? depth = null;
            var depthParam = context.GetQueryParameter("depth");
            if (!string.IsNullOrEmpty(depthParam))
            {
                if (!int.TryParse(depthParam, out var parsedDepth))
                {
                    await context.WriteBadRequestAsync($"depth must be an integer (got '{depthParam}').");
                    return;
                }

                depth = parsedDepth;
            }

            // A negative depth throws ArgumentException, which the router answers with 400.
            var result = await _useCase.ExecuteAsync(instanceId, componentType, assemblyName, componentIndex, depth,
                cancellationToken);
            await context.WriteOkAsync(result);
        }
    }
}
