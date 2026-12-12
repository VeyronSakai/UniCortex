using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.ExposeAudioMixerParameterRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-mixer/parameter/expose.
    /// </summary>
    internal sealed class ExposeAudioMixerParameterHandler
    {
        private readonly ExposeAudioMixerParameterUseCase _useCase;

        public ExposeAudioMixerParameterHandler(ExposeAudioMixerParameterUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-mixer/parameter/expose.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioMixerExposeParameter, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var (request, _) = await AudioMixerRequests.ReadBodyAsync<Request>(context,
                nameof(Request.assetPath), nameof(Request.group), nameof(Request.parameter),
                nameof(Request.exposedName));
            if (request == null ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.assetPath, nameof(Request.assetPath)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.group, nameof(Request.group)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.parameter, nameof(Request.parameter)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.exposedName, nameof(Request.exposedName)))
            {
                return;
            }

            await AudioMixerRequests.RespondAsync(context, async () =>
            {
                await _useCase.ExecuteAsync(request.assetPath, request.group, request.effectIndex, request.parameter,
                    request.exposedName, cancellationToken);
                return new ExposeAudioMixerParameterResponse(true);
            });
        }
    }
}
