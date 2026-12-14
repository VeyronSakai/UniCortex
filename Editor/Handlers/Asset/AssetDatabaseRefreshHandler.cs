using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Asset
{
    internal sealed class AssetDatabaseRefreshHandler
    {
        private readonly RefreshAssetDatabaseUseCase _useCase;

        public AssetDatabaseRefreshHandler(RefreshAssetDatabaseUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.AssetDatabaseRefresh, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            await _useCase.ExecuteAsync(cancellationToken);
            await context.WriteOkAsync(new RefreshAssetDatabaseResponse(true));
        }
    }
}
