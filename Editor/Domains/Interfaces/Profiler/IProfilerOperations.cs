using System.Collections.Generic;
using UniCortex.Editor.Domains.Models;

#nullable enable

namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Records with the Unity Profiler, reads what it recorded and changes what it records.
    /// </summary>
    internal interface IProfilerOperations
    {
        /// <summary>
        /// Opens the Profiler window if it is not open, clears the recorded frames and starts recording through
        /// the window. Returns what is recorded, a <see cref="ProfilerTargets"/> value.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">The Unity version is not supported.</exception>
        string StartRecording();

        /// <summary>
        /// Stops recording. Does nothing when the Profiler is not recording.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">The Unity version is not supported.</exception>
        void StopRecording();

        /// <summary>
        /// Returns the absolute path of a file to save the recorded frames to, given absolute or relative to the
        /// project root.
        /// </summary>
        /// <exception cref="System.ArgumentException">The path is outside the project folder.</exception>
        string ResolveSavePath(string path);

        /// <summary>
        /// Saves the recorded frames to a .data file, given absolute or relative to the project root, creating
        /// missing folders. Returns the absolute path.
        /// </summary>
        /// <exception cref="System.ArgumentException">The path is outside the project folder.</exception>
        /// <exception cref="System.InvalidOperationException">No frames are recorded.</exception>
        string SaveRecordedFrames(string path);

        /// <summary>
        /// Summarizes one thread of the frames the Profiler keeps: up to markerCount markers, the counters named
        /// in counterNames and up to callStackCount recorded call stacks.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">No frames are recorded.</exception>
        /// <exception cref="System.ArgumentException">The thread or a counter is not recorded.</exception>
        GetProfilerSummaryResponse GetSummary(int markerCount, string threadName,
            IReadOnlyList<string> counterNames, int callStackCount);

        /// <summary>
        /// Opens the Profiler window if it is not open, and returns what the Profiler records.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">The Unity version is not supported.</exception>
        GetProfilerSettingsResponse GetSettings();

        /// <summary>
        /// Changes the settings given (null leaves one as it is), checking all of them before changing any.
        /// callStacks holds <see cref="ProfilerCallStackKinds"/> values. Opens the Profiler window when modules are
        /// given. Returns true when scripts must be reloaded for Deep Profile to take effect.
        /// </summary>
        /// <exception cref="System.ArgumentException">A module or a call stack kind is not found.</exception>
        /// <exception cref="System.InvalidOperationException">
        /// Deep Profile of the Editor is changed in Play Mode, or the Unity version is not supported.
        /// </exception>
        bool ApplySettings(bool? deepProfiling, IReadOnlyList<string>? callStacks,
            IReadOnlyList<string>? activateModules, IReadOnlyList<string>? deactivateModules);
    }
}
