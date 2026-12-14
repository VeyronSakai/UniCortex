using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Editor
{
    internal sealed class StopHandler
    {
        private readonly StopUseCase _useCase;

        public StopHandler(StopUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.Stop, HandleStopAsync);
        }

        private async Task HandleStopAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            // Write the response before executing the use case.
            // Setting isPlaying = false triggers a domain reload, which can invalidate
            // the HTTP context before WriteResponseAsync is called.
            await context.WriteOkAsync(new StopResponse(success: true));
            await _useCase.ExecuteAsync(cancellationToken);
        }
    }
}
