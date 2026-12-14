using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.GameView
{
    internal sealed class AddGameViewSizeHandler
    {
        private readonly AddGameViewSizeUseCase _useCase;

        public AddGameViewSizeHandler(AddGameViewSizeUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.GameViewSizeAdd, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<AddGameViewSizeRequest>() ?? new AddGameViewSizeRequest();
            var result = await _useCase.ExecuteAsync(request.name, request.width, request.height,
                cancellationToken);
            await context.WriteOkAsync(result);
        }
    }
}
