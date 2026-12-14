using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of GET /profiler/settings: what the Profiler records.
    /// </summary>
    [Serializable]
    public class GetProfilerSettingsResponse
    {
        /// <summary>
        /// Whether the Profiler is recording.
        /// </summary>
        public bool isRecording;

        /// <summary>
        /// What is recorded, a <see cref="ProfilerTargets"/> value.
        /// </summary>
        public string target = "";

        /// <summary>
        /// Whether Deep Profile is on: every C# method call is recorded as a marker.
        /// </summary>
        public bool deepProfiling;

        /// <summary>
        /// Kinds of samples whose call stacks are recorded, <see cref="ProfilerCallStackKinds"/> values. Empty when
        /// Call Stacks is off.
        /// </summary>
        public string[] callStacks = Array.Empty<string>();

        /// <summary>
        /// Modules of the Profiler window, in the order the window lists them.
        /// </summary>
        public ProfilerModuleEntry[] modules = Array.Empty<ProfilerModuleEntry>();
    }
}
