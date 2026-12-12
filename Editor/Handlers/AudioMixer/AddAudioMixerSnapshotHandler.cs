using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.AddAudioMixerSnapshotRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-mixer/snapshot/add.
    /// </summary>
    internal sealed class AddAudioMixerSnapshotHandler
    {
        private readonly AddAudioMixerSnapshotUseCase _useCase;

        public AddAudioMixerSnapshotHandler(AddAudioMixerSnapshotUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-mixer/snapshot/add.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioMixerAddSnapshot, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var (request, _) = await AudioMixerRequests.ReadBodyAsync<Request>(context,
                nameof(Request.assetPath), nameof(Request.name));
            if (request == null ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.assetPath, nameof(Request.assetPath)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.name, nameof(Request.name)))
            {
                return;
            }

            await AudioMixerRequests.RespondAsync(context, async () => new AddAudioMixerSnapshotResponse(true,
                await _useCase.ExecuteAsync(request.assetPath, request.name, request.copyFrom, cancellationToken)));
        }
    }
}
