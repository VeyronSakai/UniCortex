using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Editor
{
    internal sealed class DomainReloadHandler
    {
        private const string CompilationFailedMessage =
            "Script compilation failed, so the domain was not reloaded. Check the compile errors in the Console.";

        private readonly RequestDomainReloadUseCase _useCase;

        public DomainReloadHandler(RequestDomainReloadUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.DomainReload, HandleDomainReloadAsync);
        }

        private async Task HandleDomainReloadAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            // Responds when the compilation has finished: 200 right before the domain reload starts
            // (the server waits for this response before it stops), or 400 when the compilation failed.
            bool reloading;
            try
            {
                reloading = await _useCase.ExecuteAsync(cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            if (!reloading)
            {
                await context.WriteBadRequestAsync(CompilationFailedMessage);
                return;
            }

            await context.WriteOkAsync(new DomainReloadResponse(success: true));
        }
    }
}
