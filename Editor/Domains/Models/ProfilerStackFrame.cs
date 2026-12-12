using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// One method of a call stack recorded by the Profiler.
    /// </summary>
    [Serializable]
    public class ProfilerStackFrame
    {
        /// <summary>
        /// Method with its assembly (e.g. "Assembly-CSharp.dll!::Enemy.Update()").
        /// </summary>
        public string method = "";

        /// <summary>
        /// Source file of the method. Empty when unknown.
        /// </summary>
        public string file = "";

        /// <summary>
        /// Line in <see cref="file"/>. 0 when unknown.
        /// </summary>
        public int line;
    }
}
