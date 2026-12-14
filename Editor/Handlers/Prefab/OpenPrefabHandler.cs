using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Prefab
{
    internal sealed class OpenPrefabHandler
    {
        private readonly OpenPrefabUseCase _useCase;

        public OpenPrefabHandler(OpenPrefabUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.PrefabOpen, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<OpenPrefabRequest>();
            if (request == null || string.IsNullOrEmpty(request.assetPath))
            {
                await context.WriteBadRequestAsync("assetPath is required.");
                return;
            }

            try
            {
                await _useCase.ExecuteAsync(request.assetPath, cancellationToken);
                await context.WriteOkAsync(new OpenPrefabResponse(true));
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
