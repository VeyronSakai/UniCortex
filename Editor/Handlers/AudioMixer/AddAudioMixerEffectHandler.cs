using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.AddAudioMixerEffectRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-mixer/effect/add.
    /// </summary>
    internal sealed class AddAudioMixerEffectHandler
    {
        private readonly AddAudioMixerEffectUseCase _useCase;

        public AddAudioMixerEffectHandler(AddAudioMixerEffectUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-mixer/effect/add.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioMixerAddEffect, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var (request, _) = await AudioMixerRequests.ReadBodyAsync<Request>(context,
                nameof(Request.assetPath), nameof(Request.group), nameof(Request.effect));
            if (request == null ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.assetPath, nameof(Request.assetPath)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.group, nameof(Request.group)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.effect, nameof(Request.effect)))
            {
                return;
            }

            await AudioMixerRequests.RespondAsync(context, async () => new AddAudioMixerEffectResponse(true,
                await _useCase.ExecuteAsync(request.assetPath, request.group, request.effect, request.index,
                    request.sendTargetGroup, request.sendTargetEffectIndex, cancellationToken)));
        }
    }
}
