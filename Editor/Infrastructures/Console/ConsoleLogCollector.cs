using System;
using System.Collections.Generic;
using System.Reflection;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class ConsoleLogCollector : IConsoleLogCollector
    {
        private static readonly Type s_logEntriesType =
            Type.GetType("UnityEditor.LogEntries, UnityEditor");

        private static readonly Type s_logEntryType =
            Type.GetType("UnityEditor.LogEntry, UnityEditor");

        private static readonly MethodInfo s_startMethod =
            s_logEntriesType?.GetMethod("StartGettingEntries",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        private static readonly MethodInfo s_endMethod =
            s_logEntriesType?.GetMethod("EndGettingEntries",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        private static readonly MethodInfo s_getEntryMethod =
            s_logEntriesType?.GetMethod("GetEntryInternal",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        private static readonly MethodInfo s_clearMethod =
            s_logEntriesType?.GetMethod("Clear",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        private static readonly PropertyInfo s_consoleFlagsProperty =
            s_logEntriesType?.GetProperty("consoleFlags",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        private static readonly MethodInfo s_setFilteringTextMethod =
            s_logEntriesType?.GetMethod("SetFilteringText",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        /// <summary>
        /// LogEntries.GetLinesAndModeFromEntryInternal, which the Console window draws its rows with. It reads the
        /// mode of a row with only its first lines, while GetEntryInternal copies the whole message with its stack
        /// trace (a few KB a row). Null when the method is missing or has another signature.
        /// </summary>
        private static readonly GetLinesAndMode s_getLinesAndMode = CreateGetLinesAndMode();

        private static readonly FieldInfo s_messageField =
            s_logEntryType?.GetField("message");

        private static readonly FieldInfo s_modeField =
            s_logEntryType?.GetField("mode");

        private static readonly FieldInfo s_callstackStartField =
            s_logEntryType?.GetField("callstackTextStartUTF16");

        // Bits of LogEntry.mode (LogMessageFlags in the Unity source).
        private const int Error = 1 << 0;
        private const int Assert = 1 << 1;
        private const int Log = 1 << 2;
        private const int Fatal = 1 << 4;
        private const int AssetImportError = 1 << 6;
        private const int AssetImportWarning = 1 << 7;
        private const int ScriptingError = 1 << 8;
        private const int ScriptingWarning = 1 << 9;
        private const int ScriptingLog = 1 << 10;
        private const int ScriptCompileError = 1 << 11;
        private const int ScriptCompileWarning = 1 << 12;
        private const int ScriptingException = 1 << 17;
        private const int ScriptingAssertion = 1 << 21;

        // Bits of LogEntries.consoleFlags (ConsoleFlags in the Unity source) that show logs, warnings and errors.
        private const int LogLevelLog = 1 << 7;
        private const int LogLevelWarning = 1 << 8;
        private const int LogLevelError = 1 << 9;

        private const int ConsoleLogLevelMask = LogLevelLog | LogLevelWarning | LogLevelError;
        private const int ErrorMask = Error | Assert | Fatal | ScriptingError | ScriptCompileError |
                                      ScriptingException | ScriptingAssertion | AssetImportError;
        private const int InfoMask = Log | ScriptingLog;
        private const int WarningMask = ScriptingWarning | ScriptCompileWarning | AssetImportWarning;

        private delegate void GetLinesAndMode(int row, int numberOfLines, ref int mask, ref string outString);

        private static GetLinesAndMode CreateGetLinesAndMode()
        {
            var method = s_logEntriesType?.GetMethod("GetLinesAndModeFromEntryInternal",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return method == null
                ? null
                : (GetLinesAndMode)Delegate.CreateDelegate(typeof(GetLinesAndMode), method, false);
        }

        /// <summary>
        /// Reads the entries through the internal LogEntries API, and returns an empty list when it is not found.
        /// Changes the Console window so that it lists every entry: its flags are set to only the three log levels,
        /// which turns off the others such as Collapse, and its search text is cleared.
        /// </summary>
        public List<ConsoleLogEntry> GetLogs(int count, bool includeStackTrace = false,
            bool showLog = true, bool showWarning = true, bool showError = true)
        {
            if (count <= 0 || s_startMethod == null || s_getEntryMethod == null || s_logEntryType == null ||
                s_modeField == null || s_messageField == null)
            {
                return new List<ConsoleLogEntry>();
            }

            s_consoleFlagsProperty?.SetValue(null, ConsoleLogLevelMask);
            s_setFilteringTextMethod?.Invoke(null, new object[] { string.Empty });

            var totalRows = (int)s_startMethod.Invoke(null, null);
            try
            {
                if (totalRows == 0)
                {
                    return new List<ConsoleLogEntry>();
                }

                var result = new List<ConsoleLogEntry>(Math.Min(count, totalRows));
                var entry = Activator.CreateInstance(s_logEntryType);
                var getEntryArguments = new[] { null, entry };

                // When a level is left out, the rows of that level are skipped by their mode alone, so that their
                // messages are not copied: asking only for errors would otherwise copy every log of the Console.
                var skipsByMode = s_getLinesAndMode != null && !(showLog && showWarning && showError);

                // Iterate from the end to collect the most recent entries first
                for (var i = totalRows - 1; i >= 0 && result.Count < count; i--)
                {
                    if (skipsByMode)
                    {
                        var rowMode = 0;
                        string firstLine = null;
                        s_getLinesAndMode(i, 1, ref rowMode, ref firstLine);
                        if (!ShouldInclude(MapMode(rowMode), showLog, showWarning, showError))
                        {
                            continue;
                        }
                    }

                    getEntryArguments[0] = i;
                    var success = (bool)s_getEntryMethod.Invoke(null, getEntryArguments);
                    if (!success)
                    {
                        continue;
                    }

                    var mode = (int)s_modeField.GetValue(entry);
                    var type = MapMode(mode);

                    if (!ShouldInclude(type, showLog, showWarning, showError))
                    {
                        continue;
                    }

                    var message = (string?)s_messageField.GetValue(entry) ?? string.Empty;
                    var callstackStart = (int?)s_callstackStartField?.GetValue(entry) ?? -1;

                    var logMessage = callstackStart > 0 && callstackStart < message.Length
                        ? message[..callstackStart]
                        : message;

                    var stackTrace = includeStackTrace && callstackStart > 0 && callstackStart < message.Length
                        ? message[callstackStart..]
                        : string.Empty;

                    result.Add(new ConsoleLogEntry(logMessage, stackTrace, type));
                }

                // Reverse to restore chronological order
                result.Reverse();
                return result;
            }
            finally
            {
                s_endMethod?.Invoke(null, null);
            }
        }

        private static bool ShouldInclude(string type, bool showLog, bool showWarning, bool showError)
        {
            return type switch
            {
                "Log" => showLog,
                "Warning" => showWarning,
                "Error" => showError,
                _ => true
            };
        }

        public void Clear()
        {
            s_clearMethod?.Invoke(null, null);
        }

        private static string MapMode(int mode)
        {
            if ((mode & ErrorMask) != 0)
            {
                return "Error";
            }

            if ((mode & WarningMask) != 0)
            {
                return "Warning";
            }

            if ((mode & InfoMask) != 0)
            {
                return "Log";
            }

            return "Log";
        }
    }
}
