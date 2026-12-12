using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.AddAudioMixerGroupRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-mixer/group/add.
    /// </summary>
    internal sealed class AddAudioMixerGroupHandler
    {
        private readonly AddAudioMixerGroupUseCase _useCase;

        public AddAudioMixerGroupHandler(AddAudioMixerGroupUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-mixer/group/add.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioMixerAddGroup, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var (request, _) = await AudioMixerRequests.ReadBodyAsync<Request>(context,
                nameof(Request.assetPath), nameof(Request.groupName));
            if (request == null ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.assetPath, nameof(Request.assetPath)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.groupName, nameof(Request.groupName)))
            {
                return;
            }

            await AudioMixerRequests.RespondAsync(context,
                () => _useCase.ExecuteAsync(request.assetPath, request.groupName, request.parentGroup,
                    cancellationToken));
        }
    }
}
