using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class GetConsoleLogsRequest
    {
        /// <summary>
        /// The most entries to return. Null means 100.
        /// </summary>
        public int? count;

        /// <summary>
        /// Whether to include stack traces. Null means false.
        /// </summary>
        public bool? stackTrace;

        /// <summary>
        /// Whether to include Log entries. Null means true.
        /// </summary>
        public bool? log;

        /// <summary>
        /// Whether to include Warning entries. Null means true.
        /// </summary>
        public bool? warning;

        /// <summary>
        /// Whether to include Error entries. Null means true.
        /// </summary>
        public bool? error;
    }
}
