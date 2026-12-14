using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Editor
{
    internal sealed class UnpauseHandler
    {
        private readonly UnpauseUseCase _useCase;

        public UnpauseHandler(UnpauseUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.Unpause, HandleUnpauseAsync);
        }

        private async Task HandleUnpauseAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            await _useCase.ExecuteAsync(cancellationToken);
            await context.WriteOkAsync(new UnpauseResponse(true));
        }
    }
}
