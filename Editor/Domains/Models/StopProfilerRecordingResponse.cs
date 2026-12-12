using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /profiler/recording/stop.
    /// </summary>
    [Serializable]
    public class StopProfilerRecordingResponse
    {
        /// <summary>
        /// Absolute path of the saved .data file. Empty when the frames were not saved.
        /// </summary>
        public string savedPath = "";
    }
}
