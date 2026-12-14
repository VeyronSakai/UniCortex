using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Scene
{
    internal sealed class SaveSceneAsHandler
    {
        private readonly SaveSceneAsUseCase _useCase;

        public SaveSceneAsHandler(SaveSceneAsUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.SceneSaveAs, HandleSaveSceneAsAsync);
        }

        private async Task HandleSaveSceneAsAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<SaveSceneAsRequest>();

            if (request == null || string.IsNullOrEmpty(request.scenePath))
            {
                await context.WriteBadRequestAsync("scenePath is required.");
                return;
            }

            try
            {
                await _useCase.ExecuteAsync(request.scenePath, cancellationToken);
                await context.WriteOkAsync(new SaveSceneAsResponse(true));
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
