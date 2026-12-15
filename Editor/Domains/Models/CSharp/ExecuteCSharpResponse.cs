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
        /// The logs emitted while the code ran: the last ones, when it emitted more than are kept.
        /// </summary>
        public List<CSharpLogEntry> logs;

        /// <summary>
        /// The number of logs emitted before the ones in logs, which were left out. 0 when logs has them all.
        /// </summary>
        public int omittedLogCount;

        /// <summary>
        /// The exception that the code threw, with its stack trace. Empty when the code returned.
        /// </summary>
        public string exception;

        public ExecuteCSharpResponse(string result, List<CSharpLogEntry> logs, string exception,
            int omittedLogCount = 0)
        {
            this.result = result;
            this.logs = logs;
            this.exception = exception;
            this.omittedLogCount = omittedLogCount;
        }
    }
}
