using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Timeline
{
    internal sealed class SetTimelineClipPropertyHandler
    {
        private readonly SetTimelineClipPropertyUseCase _useCase;

        public SetTimelineClipPropertyHandler(SetTimelineClipPropertyUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.TimelineSetClipProperty, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<SetTimelineClipPropertyRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetTimelineClipPropertyRequest.instanceId)}, {nameof(SetTimelineClipPropertyRequest.trackIndex)}, {nameof(SetTimelineClipPropertyRequest.clipIndex)}, {nameof(SetTimelineClipPropertyRequest.propertyPath)}, and {nameof(SetTimelineClipPropertyRequest.value)} are required.");
                return;
            }


            if (request.instanceId == 0)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetTimelineClipPropertyRequest.instanceId)} is required.");
                return;
            }

            if (string.IsNullOrEmpty(request.propertyPath))
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetTimelineClipPropertyRequest.propertyPath)} is required.");
                return;
            }

            if (request.value == null)
            {
                await context.WriteBadRequestAsync(
                    $"{nameof(SetTimelineClipPropertyRequest.value)} is required.");
                return;
            }

            try
            {
                await _useCase.ExecuteAsync(request.instanceId, request.trackIndex, request.clipIndex,
                    request.propertyPath, request.value, cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(new SetTimelineClipPropertyResponse(true));
        }
    }
}
