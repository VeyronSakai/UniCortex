using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class CSharpLogEntry
    {
        /// <summary>
        /// The log type: Log, Warning, Error, Assert or Exception.
        /// </summary>
        public string type;

        /// <summary>
        /// The logged message, without its stack trace.
        /// </summary>
        public string message;

        public CSharpLogEntry(string type, string message)
        {
            this.type = type;
            this.message = message;
        }
    }
}
