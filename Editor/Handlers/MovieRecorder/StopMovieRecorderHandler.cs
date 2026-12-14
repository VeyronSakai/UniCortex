using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.MovieRecorder
{
    internal sealed class StopMovieRecorderHandler
    {
        private readonly StopMovieRecordingUseCase _useCase;

        public StopMovieRecorderHandler(StopMovieRecordingUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.RecorderMovieStop, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            try
            {
                var outputPath = await _useCase.ExecuteAsync(cancellationToken);
                await context.WriteOkAsync(new StopMovieRecordingResponse(outputPath));
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
            catch (NotSupportedException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
