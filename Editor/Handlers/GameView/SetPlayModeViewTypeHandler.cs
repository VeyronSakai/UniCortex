using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.GameView
{
    internal sealed class SetPlayModeViewTypeHandler
    {
        private readonly SetPlayModeViewTypeUseCase _useCase;

        public SetPlayModeViewTypeHandler(SetPlayModeViewTypeUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.GameViewViewType, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<SetPlayModeViewTypeRequest>();

            if (request == null || string.IsNullOrEmpty(request.viewType))
            {
                await context.WriteBadRequestAsync("viewType is required.");
                return;
            }

            SetPlayModeViewTypeResponse result;
            try
            {
                result = await _useCase.ExecuteAsync(request.viewType, cancellationToken);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(result);
        }
    }
}
