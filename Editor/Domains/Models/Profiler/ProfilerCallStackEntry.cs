using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// A call stack recorded by the Profiler (Call Stacks in the CPU Usage module), added up over the recorded
    /// frames.
    /// </summary>
    [Serializable]
    public class ProfilerCallStackEntry
    {
        /// <summary>
        /// Marker of the samples recorded with this call stack (e.g. "GC.Alloc").
        /// </summary>
        public string marker = "";

        /// <summary>
        /// Number of samples recorded with this call stack.
        /// </summary>
        public int count;

        /// <summary>
        /// Bytes allocated by these samples, added up. Only for GC.Alloc; 0 for the other markers.
        /// </summary>
        public long totalBytes;

        /// <summary>
        /// The call stack, from the method that made the sample to its callers. Methods that could not be
        /// resolved are left out.
        /// </summary>
        public ProfilerStackFrame[] frames = Array.Empty<ProfilerStackFrame>();
    }
}
