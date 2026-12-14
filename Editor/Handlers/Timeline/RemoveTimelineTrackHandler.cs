using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Timeline
{
    internal sealed class RemoveTimelineTrackHandler
    {
        private readonly RemoveTimelineTrackUseCase _useCase;

        public RemoveTimelineTrackHandler(RemoveTimelineTrackUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.TimelineRemoveTrack, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<RemoveTimelineTrackRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync("instanceId and trackIndex are required.");
                return;
            }


            if (request.instanceId == 0)
            {
                await context.WriteBadRequestAsync("instanceId is required.");
                return;
            }

            try
            {
                await _useCase.ExecuteAsync(request.instanceId, request.trackIndex, cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(new RemoveTimelineTrackResponse(true));
        }
    }
}
