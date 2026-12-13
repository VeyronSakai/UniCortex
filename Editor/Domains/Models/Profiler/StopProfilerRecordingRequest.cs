using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /profiler/recording/stop.
    /// </summary>
    [Serializable]
    public class StopProfilerRecordingRequest
    {
        /// <summary>
        /// A .data file to save the recorded frames to, absolute or relative to the project root.
        /// Empty means the frames are not saved.
        /// </summary>
        public string savePath = "";
    }
}
