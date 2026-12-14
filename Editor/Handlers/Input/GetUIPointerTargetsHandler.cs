using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Input
{
    internal sealed class GetUIPointerTargetsHandler
    {
        private readonly GetUIPointerTargetsUseCase _useCase;

        public GetUIPointerTargetsHandler(GetUIPointerTargetsUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.InputUIPointerTargets, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            try
            {
                var targets = await _useCase.ExecuteAsync(cancellationToken);
                await context.WriteOkAsync(new GetUIPointerTargetsResponse(targets));
            }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }
    }
}
