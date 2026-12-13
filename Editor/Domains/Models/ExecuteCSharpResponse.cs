using System;
using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class ExecuteCSharpResponse
    {
        /// <summary>
        /// The string that the code returned. Empty when the code returned nothing or null, or threw.
        /// </summary>
        public string result;

        /// <summary>
        /// The logs emitted while the code ran.
        /// </summary>
        public List<CSharpLogEntry> logs;

        /// <summary>
        /// The exception that the code threw, with its stack trace. Empty when the code returned.
        /// </summary>
        public string exception;

        public ExecuteCSharpResponse(string result, List<CSharpLogEntry> logs, string exception)
        {
            this.result = result;
            this.logs = logs;
            this.exception = exception;
        }
    }
}
