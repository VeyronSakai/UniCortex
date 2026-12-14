using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.MovieRecorder
{
    internal sealed class RemoveMovieRecorderHandler
    {
        private readonly RemoveMovieRecorderUseCase _useCase;

        public RemoveMovieRecorderHandler(RemoveMovieRecorderUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.RecorderMovieRemove, HandleAsync);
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

                var request = JsonUtility.FromJson<RemoveMovieRecorderRequest>(body);
                await _useCase.ExecuteAsync(request.index, cancellationToken);
                await context.WriteOkAsync(new RemoveMovieRecorderResponse(true));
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
