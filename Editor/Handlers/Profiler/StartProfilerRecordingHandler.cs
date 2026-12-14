using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Profiler
{
    internal sealed class StartProfilerRecordingHandler
    {
        private readonly StartProfilerRecordingUseCase _useCase;

        public StartProfilerRecordingHandler(StartProfilerRecordingUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /profiler/recording/start.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.ProfilerRecordingStart, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            try
            {
                var target = await _useCase.ExecuteAsync(cancellationToken);
                await context.WriteOkAsync(new StartProfilerRecordingResponse { target = target });
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
