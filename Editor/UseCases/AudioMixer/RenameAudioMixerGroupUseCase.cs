using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Renames a group of an AudioMixer on the main thread.
    /// </summary>
    internal sealed class RenameAudioMixerGroupUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public RenameAudioMixerGroupUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Renames the group and returns its new path.
        /// </summary>
        public async Task<string> ExecuteAsync(string assetPath, string group, string newName,
            CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.RenameGroup(assetPath, group, newName), cancellationToken);
        }
    }
}
