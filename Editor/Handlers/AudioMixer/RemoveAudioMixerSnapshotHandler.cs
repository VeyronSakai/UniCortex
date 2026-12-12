using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using Request = UniCortex.Editor.Domains.Models.RemoveAudioMixerSnapshotRequest;

namespace UniCortex.Editor.Handlers.AudioMixer
{
    /// <summary>
    /// Handles POST /audio-mixer/snapshot/remove.
    /// </summary>
    internal sealed class RemoveAudioMixerSnapshotHandler
    {
        private readonly RemoveAudioMixerSnapshotUseCase _useCase;

        public RemoveAudioMixerSnapshotHandler(RemoveAudioMixerSnapshotUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /audio-mixer/snapshot/remove.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AudioMixerRemoveSnapshot, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var (request, _) = await AudioMixerRequests.ReadBodyAsync<Request>(context,
                nameof(Request.assetPath), nameof(Request.snapshot));
            if (request == null ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.assetPath, nameof(Request.assetPath)) ||
                await AudioMixerRequests.RejectIfEmptyAsync(context, request.snapshot, nameof(Request.snapshot)))
            {
                return;
            }

            await AudioMixerRequests.RespondAsync(context, async () => new RemoveAudioMixerSnapshotResponse(true,
                await _useCase.ExecuteAsync(request.assetPath, request.snapshot, cancellationToken)));
        }
    }
}
