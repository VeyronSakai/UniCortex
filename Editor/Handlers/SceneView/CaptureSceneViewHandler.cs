using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.SceneView
{
    internal sealed class CaptureSceneViewHandler
    {
        private readonly CaptureSceneViewUseCase _useCase;

        public CaptureSceneViewHandler(CaptureSceneViewUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.SceneViewCapture, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            try
            {
                var pngData = await _useCase.ExecuteAsync(cancellationToken);
                await context.WriteOkAsync(new CaptureSceneViewResponse(Convert.ToBase64String(pngData)));
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
