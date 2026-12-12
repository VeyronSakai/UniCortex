using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of GET /profiler/summary: the main thread of the frames the Profiler keeps.
    /// </summary>
    [Serializable]
    public class GetProfilerSummaryResponse
    {
        /// <summary>
        /// Whether the Profiler is still recording, so that more frames may come.
        /// </summary>
        public bool isRecording;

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
        /// Average CPU frame time, in milliseconds.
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
        /// Average managed allocation (GC Alloc) per frame on the main thread, in bytes.
        /// </summary>
        public long gcAllocAverageBytes;

        /// <summary>
        /// Largest managed allocation (GC Alloc) in a single frame on the main thread, in bytes.
        /// </summary>
        public long gcAllocMaxBytes;

        /// <summary>
        /// Index of the frame with the largest managed allocation.
        /// </summary>
        public int gcAllocMaxFrameIndex;

        /// <summary>
        /// Markers with the most self time, longest first.
        /// </summary>
        public ProfilerMarkerEntry[] markers = Array.Empty<ProfilerMarkerEntry>();
    }
}
