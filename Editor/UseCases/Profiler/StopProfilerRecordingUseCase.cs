using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    internal sealed class StopProfilerRecordingUseCase
    {
        private const string DataFileExtension = ".data";

        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IProfilerOperations _operations;

        public StopProfilerRecordingUseCase(IMainThreadDispatcher dispatcher, IProfilerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Stops recording, then saves the recorded frames to savePath when it is not empty.
        /// Returns the absolute path of the saved file, or an empty string when nothing was saved.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// savePath does not end with .data, or is outside the project folder. Recording is not stopped.
        /// </exception>
        public async Task<string> ExecuteAsync(string savePath, CancellationToken cancellationToken = default)
        {
            var save = !string.IsNullOrEmpty(savePath);

            // The Profiler window opens only .data files. Checked before stopping, so that a bad path changes nothing.
            if (save && !savePath.EndsWith(DataFileExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"savePath must end with {DataFileExtension}: '{savePath}'.");
            }

            return await _dispatcher.RunOnMainThreadAsync(() =>
            {
                // Resolved before stopping, for the same reason.
                var fullPath = save ? _operations.ResolveSavePath(savePath) : "";
                _operations.StopRecording();
                return save ? _operations.SaveRecordedFrames(fullPath) : "";
            }, cancellationToken);
        }
    }
}
