using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Timeline
{
    internal sealed class SetTimelineTrackPropertyHandler
    {
        private readonly SetTimelineTrackPropertyUseCase _useCase;

        public SetTimelineTrackPropertyHandler(SetTimelineTrackPropertyUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.TimelineSetTrackProperty, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<SetTimelineTrackPropertyRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetTimelineTrackPropertyRequest.instanceId)}, {nameof(SetTimelineTrackPropertyRequest.trackIndex)}, {nameof(SetTimelineTrackPropertyRequest.propertyPath)}, and {nameof(SetTimelineTrackPropertyRequest.value)} are required.");
                return;
            }


            if (request.instanceId == 0)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetTimelineTrackPropertyRequest.instanceId)} is required.");
                return;
            }

            if (string.IsNullOrEmpty(request.propertyPath))
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetTimelineTrackPropertyRequest.propertyPath)} is required.");
                return;
            }

            if (request.value == null)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetTimelineTrackPropertyRequest.value)} is required.");
                return;
            }

            try
            {
                await _useCase.ExecuteAsync(request.instanceId, request.trackIndex, request.propertyPath,
                    request.value, cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(new SetTimelineTrackPropertyResponse(true));
        }
    }
}
