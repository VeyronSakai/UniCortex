using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Editor
{
    internal sealed class PingHandler
    {
        private readonly PingUseCase _useCase;

        public PingHandler(PingUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.Ping, HandlePingAsync);
        }

        private async Task HandlePingAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var verbose = string.Equals(context.GetQueryParameter(QueryParameterNames.Verbose), "true",
                System.StringComparison.OrdinalIgnoreCase);
            var message = await _useCase.ExecuteAsync(verbose, cancellationToken);
            await context.WriteOkAsync(new PingResponse(status: "ok", message: message));
        }
    }
}
