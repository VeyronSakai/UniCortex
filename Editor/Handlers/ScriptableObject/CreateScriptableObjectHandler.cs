using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.ScriptableObject
{
    internal sealed class CreateScriptableObjectHandler
    {
        private readonly CreateScriptableObjectUseCase _useCase;

        public CreateScriptableObjectHandler(CreateScriptableObjectUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.ScriptableObjectCreate, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<CreateScriptableObjectRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(CreateScriptableObjectRequest.typeName)}, {nameof(CreateScriptableObjectRequest.assemblyName)}, and {nameof(CreateScriptableObjectRequest.assetPath)} are required.");
                return;
            }


            if (string.IsNullOrEmpty(request.typeName))
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(CreateScriptableObjectRequest.typeName)} is required.");
                return;
            }

            if (string.IsNullOrEmpty(request.assemblyName))
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(CreateScriptableObjectRequest.assemblyName)} is required.");
                return;
            }

            if (string.IsNullOrEmpty(request.assetPath))
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(CreateScriptableObjectRequest.assetPath)} is required.");
                return;
            }

            var response = await _useCase.ExecuteAsync(request.typeName, request.assemblyName, request.assetPath,
                cancellationToken);
            await context.WriteOkAsync(response);
        }
    }
}
