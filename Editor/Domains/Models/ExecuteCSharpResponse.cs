using System;
using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class ExecuteCSharpResponse
    {
        /// <summary>
        /// The returned value as text (see SPEC.md). Empty when the code returned null or threw.
        /// </summary>
        public string result;

        /// <summary>
        /// The returned value's type, e.g. "UnityEngine.Camera[]". Empty when the code returned null or threw.
        /// </summary>
        public string resultType;

        /// <summary>
        /// The logs emitted while the code ran.
        /// </summary>
        public List<CSharpLogEntry> logs;

        /// <summary>
        /// The exception that the code threw, with its stack trace. Empty when the code returned.
        /// </summary>
        public string exception;

        public ExecuteCSharpResponse(string result, string resultType, List<CSharpLogEntry> logs, string exception)
        {
            this.result = result;
            this.resultType = resultType;
            this.logs = logs;
            this.exception = exception;
        }
    }
}
