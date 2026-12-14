using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Prefab
{
    internal sealed class ClosePrefabHandler
    {
        private readonly ClosePrefabUseCase _useCase;

        public ClosePrefabHandler(ClosePrefabUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.PrefabClose, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            // The body is optional: a request without one closes without discarding changes.
            var request = await context.ReadJsonBodyAsync<ClosePrefabRequest>() ?? new ClosePrefabRequest();

            try
            {
                await _useCase.ExecuteAsync(request.discardChanges, cancellationToken);
                await context.WriteOkAsync(new ClosePrefabResponse(true));
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
