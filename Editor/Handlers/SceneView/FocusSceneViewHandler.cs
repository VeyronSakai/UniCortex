using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.SceneView
{
    internal sealed class FocusSceneViewHandler
    {
        private readonly FocusSceneViewUseCase _useCase;

        public FocusSceneViewHandler(FocusSceneViewUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.FocusSceneView, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            await _useCase.ExecuteAsync(cancellationToken);
            await context.WriteOkAsync(new FocusSceneViewResponse(true));
        }
    }
}
