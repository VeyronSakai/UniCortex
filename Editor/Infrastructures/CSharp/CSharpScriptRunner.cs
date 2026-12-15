using System;
using System.Collections.Generic;
using UniCortex.Editor.Domains.Models;
using UnityEditor;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Runs code sent to /csharp/execute on the main thread, and collects the string it returns, its logs and its
    /// exception.
    /// </summary>
    internal static class CSharpScriptRunner
    {
        /// <summary>
        /// The most logs returned for one run, the same as the default of /console/logs. Code that logs in a loop can
        /// emit tens of thousands of them, which would all be held in memory, sent, and read by the agent as tokens.
        /// The Console still has every log.
        /// </summary>
        internal const int MaxLogCount = 100;

        /// <summary>
        /// Runs the code in its own Undo group, so that one Undo reverts what it recorded through the Undo API.
        /// The group gets no name: naming it adds an Undo step even when the code records nothing, which a later Undo
        /// would revert instead of the change before it. Unity names the step after the last operation recorded.
        /// </summary>
        public static ExecuteCSharpResponse Run(Func<string> script)
        {
            var recorder = new LogRecorder();
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Application.logMessageReceived += recorder.OnLogMessageReceived;
            try
            {
                var result = script();
                return new ExecuteCSharpResponse(result, recorder.GetLogs(), null, recorder.OmittedCount);
            }
            catch (Exception exception)
            {
                return new ExecuteCSharpResponse(null, recorder.GetLogs(), exception.ToString(),
                    recorder.OmittedCount);
            }
            finally
            {
                Application.logMessageReceived -= recorder.OnLogMessageReceived;
                Undo.CollapseUndoOperations(undoGroup);
            }
        }

        /// <summary>
        /// Collects the last MaxLogCount logs emitted on the main thread while the code runs, and counts the ones
        /// before them.
        /// </summary>
        private sealed class LogRecorder
        {
            private readonly Queue<CSharpLogEntry> _logs = new();

            /// <summary>
            /// The number of logs that were dropped to keep only the last MaxLogCount.
            /// </summary>
            public int OmittedCount { get; private set; }

            /// <summary>
            /// The logs kept, in the order they were emitted.
            /// </summary>
            public List<CSharpLogEntry> GetLogs()
            {
                return new List<CSharpLogEntry>(_logs);
            }

            /// <summary>
            /// Subscribed to Application.logMessageReceived while the code runs.
            /// </summary>
            public void OnLogMessageReceived(string message, string stackTrace, LogType type)
            {
                if (_logs.Count == MaxLogCount)
                {
                    _logs.Dequeue();
                    OmittedCount++;
                }

                _logs.Enqueue(new CSharpLogEntry(type.ToString(), message));
            }
        }
    }
}
