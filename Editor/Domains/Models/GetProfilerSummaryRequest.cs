using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Query parameters of GET /profiler/summary.
    /// </summary>
    [Serializable]
    public class GetProfilerSummaryRequest
    {
        /// <summary>
        /// Name of the main thread, the thread summarized when <see cref="threadName"/> is omitted.
        /// </summary>
        public const string MainThreadName = "Main Thread";

        /// <summary>
        /// How many markers to list, from the one with the most self time.
        /// </summary>
        public int markerCount;

        /// <summary>
        /// Thread to summarize: its name, prefixed with its group and a dot when it has one (e.g. "Render Thread",
        /// "Job.Worker 0"). Threads with the same name are added up. Null for the main thread.
        /// </summary>
        public string? threadName;

        /// <summary>
        /// Names of the counters to summarize, separated by commas (e.g. "Batches Count,GPU Frame Time"). Null for
        /// none.
        /// </summary>
        public string? counters;

        /// <summary>
        /// How many recorded call stacks to list, from the one recorded most often. 0 lists none.
        /// </summary>
        public int callStackCount;
    }
}
