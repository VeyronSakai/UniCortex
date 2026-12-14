using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.ScriptableObject
{
    internal sealed class ScriptableObjectPropertiesHandler
    {
        private readonly GetScriptableObjectPropertiesUseCase _useCase;

        public ScriptableObjectPropertiesHandler(GetScriptableObjectPropertiesUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.ScriptableObjectProperties, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var assetPath = context.GetQueryParameter(nameof(GetScriptableObjectPropertiesRequest.assetPath));
            if (string.IsNullOrEmpty(assetPath))
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(GetScriptableObjectPropertiesRequest.assetPath)} query parameter is required.");
                return;
            }

            var result = await _useCase.ExecuteAsync(assetPath, cancellationToken);
            await context.WriteOkAsync(result);
        }
    }
}
