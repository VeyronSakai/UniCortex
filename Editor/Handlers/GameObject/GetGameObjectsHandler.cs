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

            var error = ParseOptionalInt(context, ParentInstanceIdName, out var parentInstanceId);
            if (error != null)
            {
                await WriteBadRequestAsync(context, error);
                return;
            }

            error = ParseOptionalInt(context, MaxResultsName, out var maxResults);
            if (error == null && maxResults < 0)
            {
                // 0 is allowed: it returns only totalCount.
                error = $"{MaxResultsName} must be 0 or greater.";
            }

            if (error != null)
            {
                await WriteBadRequestAsync(context, error);
                return;
            }

            var includeComponents = true;
            var includeComponentsParam = context.GetQueryParameter(IncludeComponentsName);
            if (!string.IsNullOrEmpty(includeComponentsParam) &&
                !bool.TryParse(includeComponentsParam, out includeComponents))
            {
                await WriteBadRequestAsync(context, $"{IncludeComponentsName} must be true or false.");
                return;
            }

            // A parentInstanceId that is not a GameObject throws ArgumentException, which the router answers with 400.
            var response = await _useCase.ExecuteAsync(query, parentInstanceId, maxResults, includeComponents,
                cancellationToken);
            await context.WriteResponseAsync(HttpStatusCodes.Ok, JsonUtility.ToJson(response));
        }

        /// <summary>
        /// Reads an optional integer parameter. Returns an error message, or null when it is omitted or valid.
        /// </summary>
        private static string ParseOptionalInt(IRequestContext context, string name, out int? value)
        {
            value = null;
            var param = context.GetQueryParameter(name);
            if (string.IsNullOrEmpty(param))
            {
                return null;
            }

            if (!int.TryParse(param, out var parsed))
            {
                return $"{name} must be an integer (got '{param}').";
            }

            value = parsed;
            return null;
        }

        private static async Task WriteBadRequestAsync(IRequestContext context, string message)
        {
            await context.WriteResponseAsync(HttpStatusCodes.BadRequest,
                JsonUtility.ToJson(new ErrorResponse(message)));
        }
    }
}
