using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.ProjectWindow
{
    internal sealed class SelectProjectWindowAssetHandler
    {
        private readonly SelectProjectWindowAssetUseCase _useCase;

        public SelectProjectWindowAssetHandler(SelectProjectWindowAssetUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.ProjectWindowSelect, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<SelectProjectWindowAssetRequest>();
            if (request == null || string.IsNullOrEmpty(request.assetPath))
            {
                await context.WriteBadRequestAsync("assetPath is required.");
                return;
            }

            await _useCase.ExecuteAsync(request.assetPath, cancellationToken);
            await context.WriteOkAsync(new SelectProjectWindowAssetResponse(true));
        }
    }
}
