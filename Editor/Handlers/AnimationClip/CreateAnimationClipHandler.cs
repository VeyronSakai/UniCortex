using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.AnimationClip
{
    internal sealed class CreateAnimationClipHandler
    {
        private readonly CreateAnimationClipUseCase _useCase;

        public CreateAnimationClipHandler(CreateAnimationClipUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AnimationClipCreate, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<CreateAnimationClipRequest>();
            if (request == null || string.IsNullOrEmpty(request.assetPath))
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(CreateAnimationClipRequest.assetPath)} is required.");
                return;
            }

            var response = await _useCase.ExecuteAsync(request.assetPath, request.loop, request.frameRate,
                cancellationToken);
            await context.WriteOkAsync(response);
        }
    }
}
