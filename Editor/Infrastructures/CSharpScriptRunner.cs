using System;
using System.Collections.Generic;
using UniCortex.Editor.Domains.Models;
using UnityEditor;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Runs code sent to /csharp/execute on the main thread, and collects its value, logs and exception.
    /// </summary>
    internal static class CSharpScriptRunner
    {
        private const string UndoGroupName = "Execute C#";

        /// <summary>
        /// Runs the code in its own Undo group, so that one Undo reverts what it recorded through the Undo API.
        /// </summary>
        public static ExecuteCSharpResponse Run(Func<object> script)
        {
            var recorder = new LogRecorder();
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoGroupName);
            Application.logMessageReceived += recorder.OnLogMessageReceived;
            try
            {
                var value = script();

                // Formatting is part of the run: a LINQ query returned by the code runs only when it is enumerated.
                var result = value == null ? null : CSharpResultFormatter.Format(value);
                return new ExecuteCSharpResponse(result, value?.GetType().ToString(), recorder.Logs, null);
            }
            catch (Exception exception)
            {
                return new ExecuteCSharpResponse(null, null, recorder.Logs, exception.ToString());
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
