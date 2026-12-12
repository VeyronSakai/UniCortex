using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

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
            var body = await context.ReadBodyAsync();
            var request = string.IsNullOrEmpty(body) ? null : JsonUtility.FromJson<StopProfilerRecordingRequest>(body);
            var savePath = request?.savePath ?? "";

            try
            {
                // A savePath without .data throws ArgumentException, which the router answers with 400.
                var savedPath = await _useCase.ExecuteAsync(savePath, cancellationToken);
                var json = JsonUtility.ToJson(new StopProfilerRecordingResponse { savedPath = savedPath });
                await context.WriteResponseAsync(HttpStatusCodes.Ok, json);
            }
            catch (InvalidOperationException ex)
            {
                // No frames to save, or an unsupported Unity version.
                var errorJson = JsonUtility.ToJson(new ErrorResponse(ex.Message));
                await context.WriteResponseAsync(HttpStatusCodes.BadRequest, errorJson);
            }
        }
    }
}
