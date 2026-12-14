using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Timeline
{
    internal sealed class CreateTimelineHandler
    {
        private readonly CreateTimelineUseCase _useCase;

        public CreateTimelineHandler(CreateTimelineUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.TimelineCreate, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<CreateTimelineRequest>();
            if (request == null || string.IsNullOrEmpty(request.assetPath))
            {
                await context.WriteBadRequestAsync("assetPath is required.");
                return;
            }

            try
            {
                var result = await _useCase.ExecuteAsync(request.assetPath, cancellationToken);
                await context.WriteOkAsync(result);
            }
            catch (NotSupportedException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
