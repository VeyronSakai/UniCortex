using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.ScriptableObject
{
    internal sealed class SetScriptableObjectPropertyHandler
    {
        private readonly SetScriptableObjectPropertyUseCase _useCase;

        public SetScriptableObjectPropertyHandler(SetScriptableObjectPropertyUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.ScriptableObjectProperty, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<SetScriptableObjectPropertyRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetScriptableObjectPropertyRequest.assetPath)}, {nameof(SetScriptableObjectPropertyRequest.propertyPath)}, and {nameof(SetScriptableObjectPropertyRequest.value)} are required.");
                return;
            }


            if (string.IsNullOrEmpty(request.assetPath))
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetScriptableObjectPropertyRequest.assetPath)} is required.");
                return;
            }

            if (string.IsNullOrEmpty(request.propertyPath))
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetScriptableObjectPropertyRequest.propertyPath)} is required.");
                return;
            }

            if (request.value == null)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetScriptableObjectPropertyRequest.value)} is required.");
                return;
            }

            await _useCase.ExecuteAsync(request.assetPath, request.propertyPath, request.value, cancellationToken);
            await context.WriteOkAsync(new SetScriptableObjectPropertyResponse(true));
        }
    }
}
