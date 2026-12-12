using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Removes a snapshot of an AudioMixer on the main thread.
    /// </summary>
    internal sealed class RemoveAudioMixerSnapshotUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public RemoveAudioMixerSnapshotUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Removes the snapshot and returns the name of the start snapshot after the removal.
        /// </summary>
        public async Task<string> ExecuteAsync(string assetPath, string snapshot,
            CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.RemoveSnapshot(assetPath, snapshot), cancellationToken);
        }
    }
}
