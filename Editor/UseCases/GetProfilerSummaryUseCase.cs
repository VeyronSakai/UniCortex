using System;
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
        /// Summarizes the main thread of the recorded frames, listing up to markerCount markers.
        /// </summary>
        /// <exception cref="ArgumentException">markerCount is less than 1.</exception>
        public async Task<GetProfilerSummaryResponse> ExecuteAsync(int markerCount,
            CancellationToken cancellationToken = default)
        {
            if (markerCount < 1)
            {
                throw new ArgumentException($"markerCount must be 1 or more: {markerCount}.");
            }

            return await _dispatcher.RunOnMainThreadAsync(() => _operations.GetSummary(markerCount),
                cancellationToken);
        }
    }
}
