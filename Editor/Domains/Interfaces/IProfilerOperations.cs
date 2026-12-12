using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Records with the Unity Profiler and reads what it recorded.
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
        /// Saves the recorded frames to a .data file, given absolute or relative to the project root, creating
        /// missing folders. Returns the absolute path.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">No frames are recorded.</exception>
        string SaveRecordedFrames(string path);

        /// <summary>
        /// Summarizes the main thread of the frames the Profiler keeps, listing up to markerCount markers.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">No frames are recorded.</exception>
        GetProfilerSummaryResponse GetSummary(int markerCount);
    }
}
