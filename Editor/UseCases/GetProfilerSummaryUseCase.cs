using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.UseCases
{
    internal sealed class GetProfilerSummaryUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IProfilerOperations _operations;

        public GetProfilerSummaryUseCase(IMainThreadDispatcher dispatcher, IProfilerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Summarizes one thread of the recorded frames: up to markerCount markers, the counters named in
        /// counterNames and up to callStackCount recorded call stacks.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// markerCount is less than 1, callStackCount is negative, threadName is empty, or the thread or a counter
        /// is not recorded.
        /// </exception>
        public async Task<GetProfilerSummaryResponse> ExecuteAsync(int markerCount, string threadName,
            IReadOnlyList<string> counterNames, int callStackCount, CancellationToken cancellationToken = default)
        {
            if (markerCount < 1)
            {
                throw new ArgumentException($"markerCount must be 1 or more: {markerCount}.");
            }

            if (callStackCount < 0)
            {
                throw new ArgumentException($"callStackCount must be 0 or more: {callStackCount}.");
            }

            if (string.IsNullOrEmpty(threadName))
            {
                throw new ArgumentException("threadName must not be empty.");
            }

            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.GetSummary(markerCount, threadName, counterNames, callStackCount),
                cancellationToken);
        }
    }
}
