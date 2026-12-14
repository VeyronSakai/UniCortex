using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Timeline
{
    internal sealed class EvaluateTimelineHandler
    {
        private readonly EvaluateTimelineUseCase _useCase;

        public EvaluateTimelineHandler(EvaluateTimelineUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.TimelineEvaluate, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<EvaluateTimelineRequest>();
            if (request == null || request.instanceId == 0)
            {
                await context.WriteBadRequestAsync("instanceId is required.");
                return;
            }

            if (request.time < 0 || double.IsNaN(request.time) || double.IsInfinity(request.time))
            {
                await context.WriteBadRequestAsync("time must be a non-negative finite number.");
                return;
            }

            try
            {
                await _useCase.ExecuteAsync(request.instanceId, request.time, cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(new EvaluateTimelineResponse(true));
        }
    }
}
