using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Editor
{
    internal sealed class SwitchPlatformHandler
    {
        private readonly SwitchPlatformUseCase _useCase;

        public SwitchPlatformHandler(SwitchPlatformUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.PlatformSwitch, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<SwitchPlatformRequest>();

            if (request == null || string.IsNullOrEmpty(request.buildTarget))
            {
                await context.WriteBadRequestAsync("buildTarget is required.");
                return;
            }

            SwitchPlatformResponse result;
            try
            {
                result = await _useCase.ExecuteAsync(request.buildTarget, cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(result);
        }
    }
}
