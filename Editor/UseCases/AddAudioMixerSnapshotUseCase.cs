using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Adds a snapshot to an AudioMixer on the main thread.
    /// </summary>
    internal sealed class AddAudioMixerSnapshotUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public AddAudioMixerSnapshotUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Adds the snapshot and returns the name of the snapshot it was copied from.
        /// </summary>
        public async Task<string> ExecuteAsync(string assetPath, string name, string copyFrom,
            CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.AddSnapshot(assetPath, name, copyFrom), cancellationToken);
        }
    }
}
