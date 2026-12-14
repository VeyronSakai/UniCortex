using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.MenuItem
{
    internal sealed class ExecuteMenuItemHandler
    {
        private readonly ExecuteMenuItemUseCase _useCase;

        public ExecuteMenuItemHandler(ExecuteMenuItemUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.MenuItemExecute, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<ExecuteMenuItemRequest>();
            if (request == null || string.IsNullOrEmpty(request.menuPath))
            {
                await context.WriteBadRequestAsync("menuPath is required.");
                return;
            }

            var success = await _useCase.ExecuteAsync(request.menuPath, cancellationToken);

            if (!success)
            {
                await context.WriteErrorAsync(HttpStatusCodes.NotFound,
                    $"Failed to execute menu item '{request.menuPath}'.");
                return;
            }

            await context.WriteOkAsync(new ExecuteMenuItemResponse(true));
        }
    }
}
