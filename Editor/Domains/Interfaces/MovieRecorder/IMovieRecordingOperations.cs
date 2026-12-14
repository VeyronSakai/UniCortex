using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Adds Movie Recorders to the Recorder window's list and records with them. Recorders are given by their index
    /// in that list. Invalid requests throw InvalidOperationException.
    /// </summary>
    internal interface IMovieRecordingOperations
    {
        /// <summary>
        /// Adds a Movie Recorder that records the Game View to outputPath, whose extension is replaced by the
        /// encoder's. Returns the recorder's name.
        /// </summary>
        string AddMovieRecorder(string name, string outputPath,
            string encoder = MovieRecorderEncoderType.UnityMediaEncoder,
            string encodingQuality = MovieRecorderEncodingQuality.Low,
            bool captureAudio = false);

        void RemoveMovieRecorder(int index);

        /// <summary>
        /// Starts recording with the Movie Recorder at index at a constant fps. Only in Play Mode, and one recording
        /// at a time. The frame rate settings of the Recorder window are restored when the recording stops, which
        /// also happens on exiting Play Mode.
        /// </summary>
        void StartMovieRecording(int index, int fps = RecorderFps.Default);

        /// <summary>
        /// Stops the recording and returns the path of the output file.
        /// </summary>
        string StopMovieRecording();
    }
}
