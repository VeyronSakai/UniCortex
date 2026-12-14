using System.Collections.Generic;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface IConsoleLogCollector
    {
        /// <summary>
        /// Returns up to count of the latest Console entries, oldest first, without the types whose show flag is
        /// false. The stack trace of an entry is empty unless includeStackTrace is true.
        /// </summary>
        List<ConsoleLogEntry> GetLogs(int count, bool includeStackTrace = false,
            bool showLog = true, bool showWarning = true, bool showError = true);
        void Clear();
    }
}
