using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of GET /profiler/summary: one thread of the frames the Profiler keeps.
    /// </summary>
    [Serializable]
    public class GetProfilerSummaryResponse
    {
        /// <summary>
        /// Whether the Profiler is still recording, so that more frames may come.
        /// </summary>
        public bool isRecording;

        /// <summary>
        /// The thread summarized by <see cref="gcAllocAverageBytes"/>, <see cref="markers"/> and
        /// <see cref="callStacks"/>.
        /// </summary>
        public string threadName = "";

        /// <summary>
        /// Index of the first frame summarized.
        /// </summary>
        public int firstFrameIndex;

        /// <summary>
        /// Index of the last frame summarized.
        /// </summary>
        public int lastFrameIndex;

        /// <summary>
        /// Number of frames summarized.
        /// </summary>
        public int frameCount;

        /// <summary>
        /// Average CPU frame time, in milliseconds. Frame times are of the whole frame, whatever the thread.
        /// </summary>
        public float cpuFrameTimeAverageMs;

        /// <summary>
        /// 95th percentile of the CPU frame time, in milliseconds.
        /// </summary>
        public float cpuFrameTimeP95Ms;

        /// <summary>
        /// Longest CPU frame time, in milliseconds.
        /// </summary>
        public float cpuFrameTimeMaxMs;

        /// <summary>
        /// Index of the frame with the longest CPU frame time.
        /// </summary>
        public int slowestFrameIndex;

        /// <summary>
        /// Average managed allocation (GC Alloc) per frame on the thread, in bytes.
        /// </summary>
        public long gcAllocAverageBytes;

        /// <summary>
        /// Largest managed allocation (GC Alloc) in a single frame on the thread, in bytes.
        /// </summary>
        public long gcAllocMaxBytes;

        /// <summary>
        /// Index of the frame with the largest managed allocation.
        /// </summary>
        public int gcAllocMaxFrameIndex;

        /// <summary>
        /// Markers of the thread with the most self time, longest first.
        /// </summary>
        public ProfilerMarkerEntry[] markers = Array.Empty<ProfilerMarkerEntry>();

        /// <summary>
        /// The counters asked for, in the order asked. Counters are read from the main thread.
        /// </summary>
        public ProfilerCounterEntry[] counters = Array.Empty<ProfilerCounterEntry>();

        /// <summary>
        /// Call stacks recorded on the thread, most often first. Empty unless Call Stacks was on while recording.
        /// </summary>
        public ProfilerCallStackEntry[] callStacks = Array.Empty<ProfilerCallStackEntry>();
    }
}
