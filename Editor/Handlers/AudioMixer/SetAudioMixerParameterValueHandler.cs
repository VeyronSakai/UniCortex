using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.SetAudioMixerParameterValueRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-mixer/parameter/value.
    /// </summary>
    internal sealed class SetAudioMixerParameterValueHandler
    {
        private readonly SetAudioMixerParameterValueUseCase _useCase;

        public SetAudioMixerParameterValueHandler(SetAudioMixerParameterValueUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-mixer/parameter/value.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioMixerParameterValue, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var (request, body) = await AudioMixerRequests.ReadBodyAsync<Request>(context,
                nameof(Request.assetPath), nameof(Request.group), nameof(Request.parameter));
            if (request == null ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.assetPath, nameof(Request.assetPath)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.group, nameof(Request.group)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.parameter, nameof(Request.parameter)))
            {
                return;
            }

            // JsonUtility leaves an omitted float at 0, which is a valid value (e.g. 0 dB), so the field itself is
            // required.
            if (!body.Contains("\"" + nameof(Request.value) + "\""))
            {
                await AudioMixerRequests.WriteRequiredErrorAsync(context, nameof(Request.value));
                return;
            }

            await AudioMixerRequests.RespondAsync(context,
                () => _useCase.ExecuteAsync(request.assetPath, request.group, request.effectIndex, request.parameter,
                    request.value, request.snapshot, cancellationToken));
        }
    }
}
