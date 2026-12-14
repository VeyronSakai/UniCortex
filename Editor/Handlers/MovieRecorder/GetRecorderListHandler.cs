using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.MovieRecorder
{
    internal sealed class GetRecorderListHandler
    {
        private readonly GetRecorderListUseCase _useCase;

        public GetRecorderListHandler(GetRecorderListUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.RecorderAllList, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            try
            {
                var entries = await _useCase.ExecuteAsync(cancellationToken);
                await context.WriteOkAsync(new GetRecorderListResponse(entries));
            }
            catch (NotSupportedException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
