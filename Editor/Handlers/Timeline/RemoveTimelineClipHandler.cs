using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Timeline
{
    internal sealed class RemoveTimelineClipHandler
    {
        private readonly RemoveTimelineClipUseCase _useCase;

        public RemoveTimelineClipHandler(RemoveTimelineClipUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.TimelineRemoveClip, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<RemoveTimelineClipRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync("instanceId, trackIndex, and clipIndex are required.");
                return;
            }


            if (request.instanceId == 0)
            {
                await context.WriteBadRequestAsync("instanceId is required.");
                return;
            }

            try
            {
                await _useCase.ExecuteAsync(request.instanceId, request.trackIndex, request.clipIndex,
                    cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(new RemoveTimelineClipResponse(true));
        }
    }
}
