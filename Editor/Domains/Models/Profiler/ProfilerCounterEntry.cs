using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Values of one Profiler counter over the recorded frames.
    /// </summary>
    [Serializable]
    public class ProfilerCounterEntry
    {
        /// <summary>
        /// Counter name (e.g. "Batches Count").
        /// </summary>
        public string name = "";

        /// <summary>
        /// Unit of the values: Count, Bytes, TimeNanoseconds, Percent, FrequencyHz or Undefined.
        /// </summary>
        public string unit = "";

        /// <summary>
        /// Number of frames that have a value of the counter.
        /// </summary>
        public int frameCount;

        /// <summary>
        /// Average value per frame.
        /// </summary>
        public double average;

        /// <summary>
        /// The largest value in a single frame.
        /// </summary>
        public double max;

        /// <summary>
        /// Index of the frame with the largest value.
        /// </summary>
        public int maxFrameIndex;

        /// <summary>
        /// Value in the last frame that has one. For memory counters, the memory at the end of the recording.
        /// </summary>
        public double last;
    }
}
