using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.AnimationClip
{
    internal sealed class RemoveAnimationCurveHandler
    {
        private readonly RemoveAnimationCurveUseCase _useCase;

        public RemoveAnimationCurveHandler(RemoveAnimationCurveUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AnimationClipRemoveCurve, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<RemoveAnimationCurveRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(RemoveAnimationCurveRequest.assetPath)}, {nameof(RemoveAnimationCurveRequest.componentType)}, {nameof(RemoveAnimationCurveRequest.assemblyName)}, and {nameof(RemoveAnimationCurveRequest.propertyName)} are required.");
                return;
            }


            var missingField = AnimationCurveRequestValidator.FindMissingField(request.assetPath,
                request.componentType, request.assemblyName, request.propertyName);
            if (missingField != null)
            {
                await context.WriteBadRequestAsync($"{missingField} is required.");
                return;
            }

            await _useCase.ExecuteAsync(request.assetPath, request.animatorRelativePath, request.componentType,
                request.assemblyName, request.propertyName, cancellationToken);
            await context.WriteOkAsync(new RemoveAnimationCurveResponse(true));
        }
    }
}
