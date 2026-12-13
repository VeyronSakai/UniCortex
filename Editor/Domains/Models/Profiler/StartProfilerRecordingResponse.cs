using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /profiler/recording/start.
    /// </summary>
    [Serializable]
    public class StartProfilerRecordingResponse
    {
        /// <summary>
        /// What is being recorded: a <see cref="ProfilerTargets"/> value.
        /// </summary>
        public string target = "";
    }
}
