using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Scene
{
    internal sealed class DiscardSceneChangesHandler
    {
        private readonly DiscardSceneChangesUseCase _useCase;

        public DiscardSceneChangesHandler(DiscardSceneChangesUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.SceneDiscard, HandleDiscardSceneChangesAsync);
        }

        private async Task HandleDiscardSceneChangesAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            try
            {
                await _useCase.ExecuteAsync(cancellationToken);
                await context.WriteOkAsync(new DiscardSceneChangesResponse(true));
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
