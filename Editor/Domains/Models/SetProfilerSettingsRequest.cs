using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Body of POST /profiler/settings. Only the fields given are changed.
    /// </summary>
    [Serializable]
    public class SetProfilerSettingsRequest
    {
        /// <summary>
        /// Turns Deep Profile on or off. Changing it in the Editor reloads scripts, so it is refused in Play Mode.
        /// </summary>
        public bool? deepProfiling;

        /// <summary>
        /// Kinds of samples to record call stacks for, <see cref="ProfilerCallStackKinds"/> values. Replaces the
        /// current kinds; empty turns Call Stacks off.
        /// </summary>
        public string[]? callStacks;

        /// <summary>
        /// Names of the modules to activate, as listed by GET /profiler/settings.
        /// </summary>
        public string[]? activateModules;

        /// <summary>
        /// Names of the modules to deactivate, as listed by GET /profiler/settings.
        /// </summary>
        public string[]? deactivateModules;
    }
}
