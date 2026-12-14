using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Scene
{
    internal sealed class CreateSceneHandler
    {
        private readonly CreateSceneUseCase _useCase;

        public CreateSceneHandler(CreateSceneUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.SceneCreate, HandleCreateSceneAsync);
        }

        private async Task HandleCreateSceneAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<CreateSceneRequest>();
            if (request == null || string.IsNullOrEmpty(request.scenePath))
            {
                await context.WriteBadRequestAsync("scenePath is required.");
                return;
            }

            try
            {
                var success = await _useCase.ExecuteAsync(request.scenePath, cancellationToken);
                if (!success)
                {
                    await context.WriteErrorAsync(HttpStatusCodes.InternalServerError, "Failed to create scene.");
                    return;
                }

                await context.WriteOkAsync(new CreateSceneResponse(true));
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
