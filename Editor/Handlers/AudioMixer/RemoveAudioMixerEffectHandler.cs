using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.RemoveAudioMixerEffectRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-mixer/effect/remove.
    /// </summary>
    internal sealed class RemoveAudioMixerEffectHandler
    {
        private readonly RemoveAudioMixerEffectUseCase _useCase;

        public RemoveAudioMixerEffectHandler(RemoveAudioMixerEffectUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-mixer/effect/remove.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioMixerRemoveEffect, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var (request, _) = await AudioMixerRequests.ReadBodyAsync<Request>(context,
                nameof(Request.assetPath), nameof(Request.group));
            if (request == null ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.assetPath, nameof(Request.assetPath)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.group, nameof(Request.group)))
            {
                return;
            }

            await AudioMixerRequests.RespondAsync(context, async () => new RemoveAudioMixerEffectResponse(true,
                await _useCase.ExecuteAsync(request.assetPath, request.group, request.effectIndex,
                    cancellationToken)));
        }
    }
}
