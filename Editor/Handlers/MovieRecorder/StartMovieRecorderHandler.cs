using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.MovieRecorder
{
    internal sealed class StartMovieRecorderHandler
    {
        private readonly StartMovieRecordingUseCase _useCase;

        public StartMovieRecorderHandler(StartMovieRecordingUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.RecorderMovieStart, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            try
            {
                var body = await context.ReadBodyAsync();
                if (string.IsNullOrEmpty(body))
                {
                    await context.WriteBadRequestAsync("Request body is required.");
                    return;
                }

                var request = JsonUtility.FromJson<StartMovieRecordingRequest>(body);
                var fps = request.fps > 0 ? request.fps : RecorderFps.Default;
                await _useCase.ExecuteAsync(request.index, fps, cancellationToken);
                await context.WriteOkAsync(new StartMovieRecordingResponse(true));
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
