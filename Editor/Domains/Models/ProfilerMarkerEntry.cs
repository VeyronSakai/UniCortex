using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Self time of one marker on the main thread, added up over the recorded frames.
    /// </summary>
    [Serializable]
    public class ProfilerMarkerEntry
    {
        /// <summary>
        /// Marker name as shown in the CPU Usage module (e.g. "Camera.Render").
        /// </summary>
        public string name = "";

        /// <summary>
        /// Self time added up over all the frames, in milliseconds.
        /// </summary>
        public float selfTimeTotalMs;

        /// <summary>
        /// <see cref="selfTimeTotalMs"/> divided by the number of frames, in milliseconds.
        /// </summary>
        public float selfTimePerFrameMs;

        /// <summary>
        /// The largest self time in a single frame, in milliseconds.
        /// </summary>
        public float selfTimeMaxMs;

        /// <summary>
        /// Number of calls added up over all the frames.
        /// </summary>
        public int calls;
    }
}
