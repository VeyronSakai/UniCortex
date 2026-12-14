using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.GameView
{
    internal sealed class SetSimulatorDeviceHandler
    {
        private readonly SetSimulatorDeviceUseCase _useCase;

        public SetSimulatorDeviceHandler(SetSimulatorDeviceUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.SimulatorDevice, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<SetSimulatorDeviceRequest>()
                          ?? new SetSimulatorDeviceRequest();

            SetSimulatorDeviceResponse result;
            try
            {
                result = await _useCase.ExecuteAsync(request.index, request.rotation, cancellationToken);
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
