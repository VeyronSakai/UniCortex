using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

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
                var json = JsonUtility.ToJson(new StartProfilerRecordingResponse { target = target });
                await context.WriteResponseAsync(HttpStatusCodes.Ok, json);
            }
            catch (InvalidOperationException ex)
            {
                var errorJson = JsonUtility.ToJson(new ErrorResponse(ex.Message));
                await context.WriteResponseAsync(HttpStatusCodes.BadRequest, errorJson);
            }
        }
    }
}
