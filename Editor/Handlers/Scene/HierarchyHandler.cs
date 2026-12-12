using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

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
            // Stops at the first invalid parameter. The variables are set first, since ?? may skip the later call.
            int? parentInstanceId = null, depth = null;
            var error = OptionalQueryParameters.ParseInt(context, ParentInstanceIdName, out parentInstanceId) ??
                        OptionalQueryParameters.ParseNonNegativeInt(context, DepthName, out depth);
            if (error != null)
            {
                await context.WriteResponseAsync(HttpStatusCodes.BadRequest,
                    JsonUtility.ToJson(new ErrorResponse(error)));
                return;
            }

            // A parentInstanceId that is not a GameObject in a loaded scene throws ArgumentException, which the router
            // answers with 400.
            var result = await _useCase.ExecuteAsync(parentInstanceId, depth, cancellationToken);
            var json = JsonUtility.ToJson(result);
            await context.WriteResponseAsync(HttpStatusCodes.Ok, json);
        }
    }
}
