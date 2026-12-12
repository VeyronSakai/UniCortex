using System;
using System.Linq;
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
        private const int DefaultCallStackCount = 10;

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
            if (!TryGetCount(context, "markerCount", DefaultMarkerCount, out var markerCount, out var error) ||
                !TryGetCount(context, "callStackCount", DefaultCallStackCount, out var callStackCount, out error))
            {
                var errorJson = JsonUtility.ToJson(new ErrorResponse(error));
                await context.WriteResponseAsync(HttpStatusCodes.BadRequest, errorJson);
                return;
            }

            var threadName = context.GetQueryParameter("threadName");
            if (string.IsNullOrEmpty(threadName))
            {
                threadName = GetProfilerSummaryRequest.MainThreadName;
            }

            var counterNames = (context.GetQueryParameter("counters") ?? "")
                .Split(',')
                .Select(name => name.Trim())
                .Where(name => name.Length > 0)
                .Distinct()
                .ToArray();

            try
            {
                // Counts out of range, and a thread or counter that is not recorded, throw ArgumentException,
                // which the router answers with 400.
                var summary = await _useCase.ExecuteAsync(markerCount, threadName, counterNames, callStackCount,
                    cancellationToken);
                await context.WriteResponseAsync(HttpStatusCodes.Ok, JsonUtility.ToJson(summary));
            }
            catch (InvalidOperationException ex)
            {
                // No frames are recorded.
                var errorJson = JsonUtility.ToJson(new ErrorResponse(ex.Message));
                await context.WriteResponseAsync(HttpStatusCodes.BadRequest, errorJson);
            }
        }

        /// <summary>
        /// Reads an integer query parameter, using defaultValue when it is omitted.
        /// </summary>
        private static bool TryGetCount(IRequestContext context, string name, int defaultValue, out int value,
            out string error)
        {
            value = defaultValue;
            error = "";
            var param = context.GetQueryParameter(name);
            if (string.IsNullOrEmpty(param) || int.TryParse(param, out value))
            {
                return true;
            }

            error = $"{name} must be an integer: '{param}'.";
            return false;
        }
    }
}
