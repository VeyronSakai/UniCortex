using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles GET /audio-mixer.
    /// </summary>
    internal sealed class AudioMixerHandler
    {
        private readonly GetAudioMixerUseCase _useCase;

        public AudioMixerHandler(GetAudioMixerUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers GET /audio-mixer.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.AudioMixer, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var assetPath = context.GetQueryParameter(nameof(GetAudioMixerRequest.assetPath));
            if (await AudioMixerRequests.RejectIfEmptyAsync(context, assetPath, nameof(GetAudioMixerRequest.assetPath)))
            {
                return;
            }

            await AudioMixerRequests.RespondAsync(context, () => _useCase.ExecuteAsync(assetPath, cancellationToken));
        }
    }
}
