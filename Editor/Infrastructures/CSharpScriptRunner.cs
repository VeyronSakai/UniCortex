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
                return new ExecuteCSharpResponse(script(), recorder.Logs, null);
            }
            catch (Exception exception)
            {
                return new ExecuteCSharpResponse(null, recorder.Logs, exception.ToString());
            }
            finally
            {
                Application.logMessageReceived -= recorder.OnLogMessageReceived;
                Undo.CollapseUndoOperations(undoGroup);
            }
        }

        /// <summary>
        /// Collects the logs emitted on the main thread while the code runs.
        /// </summary>
        private sealed class LogRecorder
        {
            /// <summary>
            /// The logs collected so far, in the order they were emitted.
            /// </summary>
            public List<CSharpLogEntry> Logs { get; } = new();

            /// <summary>
            /// Subscribed to Application.logMessageReceived while the code runs.
            /// </summary>
            public void OnLogMessageReceived(string message, string stackTrace, LogType type)
            {
                Logs.Add(new CSharpLogEntry(type.ToString(), message));
            }
        }
    }
}
