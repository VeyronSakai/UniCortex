using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Timeline
{
    internal sealed class BindTimelineTrackHandler
    {
        private readonly BindTimelineTrackUseCase _useCase;

        public BindTimelineTrackHandler(BindTimelineTrackUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.TimelineBindTrack, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<BindTimelineTrackRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync("instanceId, trackIndex, and targetInstanceId are required.");
                return;
            }


            if (request.instanceId == 0)
            {
                await context.WriteBadRequestAsync("instanceId is required.");
                return;
            }

            if (request.targetInstanceId == 0)
            {
                await context.WriteBadRequestAsync("targetInstanceId is required.");
                return;
            }

            try
            {
                await _useCase.ExecuteAsync(request.instanceId, request.trackIndex, request.targetInstanceId,
                    cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(new BindTimelineTrackResponse(true));
        }
    }
}
