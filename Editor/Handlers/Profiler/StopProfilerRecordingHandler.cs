using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Profiler
{
    internal sealed class StopProfilerRecordingHandler
    {
        private readonly StopProfilerRecordingUseCase _useCase;

        public StopProfilerRecordingHandler(StopProfilerRecordingUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /profiler/recording/stop.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.ProfilerRecordingStop, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<StopProfilerRecordingRequest>();
            var savePath = request?.savePath ?? "";

            try
            {
                // A savePath without .data throws ArgumentException, which the router answers with 400.
                var savedPath = await _useCase.ExecuteAsync(savePath, cancellationToken);
                await context.WriteOkAsync(new StopProfilerRecordingResponse { savedPath = savedPath });
            }
            catch (InvalidOperationException ex)
            {
                // No frames to save, or an unsupported Unity version.
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
