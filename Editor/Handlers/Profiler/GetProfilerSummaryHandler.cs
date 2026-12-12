using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.Profiler
{
    internal sealed class GetProfilerSummaryHandler
    {
        private const int DefaultMarkerCount = 10;

        private readonly GetProfilerSummaryUseCase _useCase;

        public GetProfilerSummaryHandler(GetProfilerSummaryUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers GET /profiler/summary.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.ProfilerSummary, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var markerCount = DefaultMarkerCount;
            var markerCountParam = context.GetQueryParameter("markerCount");
            if (!string.IsNullOrEmpty(markerCountParam) && !int.TryParse(markerCountParam, out markerCount))
            {
                var errorJson = JsonUtility.ToJson(
                    new ErrorResponse($"markerCount must be an integer: '{markerCountParam}'."));
                await context.WriteResponseAsync(HttpStatusCodes.BadRequest, errorJson);
                return;
            }

            try
            {
                // A markerCount less than 1 throws ArgumentException, which the router answers with 400.
                var summary = await _useCase.ExecuteAsync(markerCount, cancellationToken);
                await context.WriteResponseAsync(HttpStatusCodes.Ok, JsonUtility.ToJson(summary));
            }
            catch (InvalidOperationException ex)
            {
                // No frames are recorded.
                var errorJson = JsonUtility.ToJson(new ErrorResponse(ex.Message));
                await context.WriteResponseAsync(HttpStatusCodes.BadRequest, errorJson);
            }
        }
    }
}
