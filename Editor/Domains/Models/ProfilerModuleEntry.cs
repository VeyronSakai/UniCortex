using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// A module of the Profiler window and whether it is active.
    /// </summary>
    [Serializable]
    public class ProfilerModuleEntry
    {
        /// <summary>
        /// Name shown in the Profiler window (e.g. "Rendering").
        /// </summary>
        public string name = "";

        /// <summary>
        /// Whether the module is active: shown in the window and collecting its data.
        /// </summary>
        public bool active;
    }
}
