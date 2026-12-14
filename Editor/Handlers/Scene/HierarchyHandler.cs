using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Scene
{
    internal sealed class HierarchyHandler
    {
        private const string ParentInstanceIdName = nameof(GetHierarchyRequest.parentInstanceId);
        private const string DepthName = nameof(GetHierarchyRequest.depth);

        private readonly GetHierarchyUseCase _useCase;

        public HierarchyHandler(GetHierarchyUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.Hierarchy, HandleHierarchyAsync);
        }

        private async Task HandleHierarchyAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            // Stops at the first invalid parameter. depth is set first, since ?? may skip its call.
            int? depth = null;
            var error = OptionalQueryParameters.ParseInt(context, ParentInstanceIdName, out var parentInstanceId) ??
                        OptionalQueryParameters.ParseNonNegativeInt(context, DepthName, out depth);
            if (error != null)
            {
                await context.WriteBadRequestAsync(error);
                return;
            }

            // A parentInstanceId that is not a GameObject in a loaded scene throws ArgumentException, which the router
            // answers with 400.
            var result = await _useCase.ExecuteAsync(parentInstanceId, depth, cancellationToken);
            await context.WriteOkAsync(result);
        }
    }
}
