using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.RenameAudioMixerGroupRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-mixer/group/rename.
    /// </summary>
    internal sealed class RenameAudioMixerGroupHandler
    {
        private readonly RenameAudioMixerGroupUseCase _useCase;

        public RenameAudioMixerGroupHandler(RenameAudioMixerGroupUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-mixer/group/rename.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioMixerRenameGroup, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var (request, _) = await AudioMixerRequests.ReadBodyAsync<Request>(context,
                nameof(Request.assetPath), nameof(Request.group), nameof(Request.newName));
            if (request == null ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.assetPath, nameof(Request.assetPath)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.group, nameof(Request.group)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.newName, nameof(Request.newName)))
            {
                return;
            }

            await AudioMixerRequests.RespondAsync(context, async () => new RenameAudioMixerGroupResponse(true,
                await _useCase.ExecuteAsync(request.assetPath, request.group, request.newName, cancellationToken)));
        }
    }
}
