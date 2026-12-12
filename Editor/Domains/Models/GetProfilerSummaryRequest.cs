using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Query parameters of GET /profiler/summary.
    /// </summary>
    [Serializable]
    public class GetProfilerSummaryRequest
    {
        /// <summary>
        /// How many markers to list, from the one with the most self time.
        /// </summary>
        public int markerCount;
    }
}
