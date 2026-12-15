using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.GameView
{
    internal sealed class CaptureGameViewHandler
    {
        private readonly CaptureGameViewUseCase _useCase;

        public CaptureGameViewHandler(CaptureGameViewUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.GameViewCapture, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            try
            {
                var drawSafeArea = ParseBool(
                    context.GetQueryParameter(nameof(CaptureGameViewRequest.drawSafeArea))) ?? false;
                var deviceFrame = ParseBool(
                    context.GetQueryParameter(nameof(CaptureGameViewRequest.deviceFrame)));
                var pngData = await _useCase.ExecuteAsync(drawSafeArea, deviceFrame, cancellationToken);
                await context.WriteOkAsync(new CaptureGameViewResponse(Convert.ToBase64String(pngData)));
            }
            catch (InvalidOperationException ex)
            {
                await context.WriteBadRequestAsync(ex.Message);
            }
        }

        /// <summary>
        /// Returns null when the value is omitted or is not "true" or "false" (case-insensitive).
        /// </summary>
        private static bool? ParseBool(string value)
        {
            return bool.TryParse(value, out var parsed) ? parsed : (bool?)null;
        }
    }
}
