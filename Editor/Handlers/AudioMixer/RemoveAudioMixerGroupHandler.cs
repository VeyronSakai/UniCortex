using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.RemoveAudioMixerGroupRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-mixer/group/remove.
    /// </summary>
    internal sealed class RemoveAudioMixerGroupHandler
    {
        private readonly RemoveAudioMixerGroupUseCase _useCase;

        public RemoveAudioMixerGroupHandler(RemoveAudioMixerGroupUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-mixer/group/remove.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioMixerRemoveGroup, HandleAsync);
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

            await AudioMixerRequests.RespondAsync(context, async () => new RemoveAudioMixerGroupResponse(true,
                await _useCase.ExecuteAsync(request.assetPath, request.group, cancellationToken)));
        }
    }
}
