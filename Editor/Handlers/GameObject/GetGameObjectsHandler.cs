using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.GameObject
{
    internal sealed class GetGameObjectsHandler
    {
        private const string ParentInstanceIdName = "parentInstanceId";
        private const string MaxResultsName = "maxResults";
        private const string IncludeComponentsName = "includeComponents";

        private readonly GetGameObjectsUseCase _useCase;

        public GetGameObjectsHandler(GetGameObjectsUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.GameObjects, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var query = context.GetQueryParameter("query");

            if (string.IsNullOrEmpty(query))
            {
                await WriteBadRequestAsync(context, "query is required.");
                return;
            }

            // Stops at the first invalid parameter. The variables are set first, since ?? may skip the later calls.
            int? parentInstanceId = null, maxResults = null;
            bool? includeComponents = null;
            var error = OptionalQueryParameters.ParseInt(context, ParentInstanceIdName, out parentInstanceId) ??
                        OptionalQueryParameters.ParseNonNegativeInt(context, MaxResultsName, out maxResults) ??
                        OptionalQueryParameters.ParseBool(context, IncludeComponentsName, out includeComponents);
            if (error != null)
            {
                await WriteBadRequestAsync(context, error);
                return;
            }

            // A parentInstanceId that is not a GameObject throws ArgumentException, which the router answers with 400.
            // maxResults 0 is allowed: it returns only totalCount.
            var response = await _useCase.ExecuteAsync(query, parentInstanceId, maxResults, includeComponents ?? true,
                cancellationToken);
            await context.WriteResponseAsync(HttpStatusCodes.Ok, JsonUtility.ToJson(response));
        }

        private static async Task WriteBadRequestAsync(IRequestContext context, string message)
        {
            await context.WriteResponseAsync(HttpStatusCodes.BadRequest,
                JsonUtility.ToJson(new ErrorResponse(message)));
        }
    }
}
