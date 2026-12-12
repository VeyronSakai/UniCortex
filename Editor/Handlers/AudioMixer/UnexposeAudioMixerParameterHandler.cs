using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.UnexposeAudioMixerParameterRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-mixer/parameter/unexpose.
    /// </summary>
    internal sealed class UnexposeAudioMixerParameterHandler
    {
        private readonly UnexposeAudioMixerParameterUseCase _useCase;

        public UnexposeAudioMixerParameterHandler(UnexposeAudioMixerParameterUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-mixer/parameter/unexpose.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioMixerUnexposeParameter, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var (request, _) = await AudioMixerRequests.ReadBodyAsync<Request>(context,
                nameof(Request.assetPath), nameof(Request.exposedName));
            if (request == null ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.assetPath, nameof(Request.assetPath)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.exposedName, nameof(Request.exposedName)))
            {
                return;
            }

            await AudioMixerRequests.RespondAsync(context, async () =>
            {
                await _useCase.ExecuteAsync(request.assetPath, request.exposedName, cancellationToken);
                return new UnexposeAudioMixerParameterResponse(true);
            });
        }
    }
}
