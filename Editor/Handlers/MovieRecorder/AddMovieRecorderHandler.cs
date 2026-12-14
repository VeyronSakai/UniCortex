using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.MovieRecorder
{
    internal sealed class AddMovieRecorderHandler
    {
        private readonly AddMovieRecorderUseCase _useCase;

        public AddMovieRecorderHandler(AddMovieRecorderUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.RecorderMovieAdd, HandleAsync);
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

                var request = JsonUtility.FromJson<AddMovieRecorderRequest>(body);
                if (string.IsNullOrEmpty(request.name))
                {
                    await context.WriteBadRequestAsync("name is required.");
                    return;
                }

                if (string.IsNullOrEmpty(request.outputPath))
                {
                    await context.WriteBadRequestAsync("outputPath is required.");
                    return;
                }

                var name = await _useCase.ExecuteAsync(
                    request.name, request.outputPath,
                    request.encoder ?? string.Empty,
                    request.encodingQuality ?? string.Empty,
                    request.captureAudio,
                    cancellationToken);
                await context.WriteOkAsync(new AddMovieRecorderResponse(name));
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
