using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.SetAudioSourceOutputRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-source/output/set.
    /// </summary>
    internal sealed class SetAudioSourceOutputHandler
    {
        private readonly SetAudioSourceOutputUseCase _useCase;

        public SetAudioSourceOutputHandler(SetAudioSourceOutputUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-source/output/set.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioSourceSetOutput, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var (request, _) = await AudioMixerRequests.ReadBodyAsync<Request>(context,
                nameof(Request.instanceId), nameof(Request.assetPath), nameof(Request.group));
            if (request == null)
            {
                return;
            }

            if (request.instanceId == 0)
            {
                await AudioMixerRequests.WriteRequiredErrorAsync(context, nameof(Request.instanceId));
                return;
            }

            if (await AudioMixerRequests.RejectIfEmptyAsync(context, request.assetPath, nameof(Request.assetPath)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.group, nameof(Request.group)))
            {
                return;
            }

            await AudioMixerRequests.RespondAsync(context, async () =>
            {
                await _useCase.ExecuteAsync(request.instanceId, request.componentIndex, request.assetPath,
                    request.group, cancellationToken);
                return new SetAudioSourceOutputResponse(true);
            });
        }
    }
}
