using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.AnimationClip
{
    internal sealed class SetAnimationCurveHandler
    {
        private readonly SetAnimationCurveUseCase _useCase;

        public SetAnimationCurveHandler(SetAnimationCurveUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AnimationClipSetCurve, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<SetAnimationCurveRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetAnimationCurveRequest.assetPath)}, {nameof(SetAnimationCurveRequest.componentType)}, {nameof(SetAnimationCurveRequest.assemblyName)}, {nameof(SetAnimationCurveRequest.propertyName)}, and {nameof(SetAnimationCurveRequest.keys)} are required.");
                return;
            }


            var missingField = AnimationCurveRequestValidator.FindMissingField(request.assetPath,
                request.componentType, request.assemblyName, request.propertyName);
            if (missingField != null)
            {
                await context.WriteBadRequestAsync($"{missingField} is required.");
                return;
            }

            if (request.keys == null || request.keys.Count == 0)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetAnimationCurveRequest.keys)} must contain at least one key.");
                return;
            }

            await _useCase.ExecuteAsync(request.assetPath, request.animatorRelativePath, request.componentType,
                request.assemblyName, request.propertyName, request.keys, cancellationToken);
            await context.WriteOkAsync(new SetAnimationCurveResponse(true));
        }
    }
}
