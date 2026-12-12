using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Removes a group of an AudioMixer with its children on the main thread.
    /// </summary>
    internal sealed class RemoveAudioMixerGroupUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public RemoveAudioMixerGroupUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Removes the group and returns the paths of the removed groups.
        /// </summary>
        public async Task<string[]> ExecuteAsync(string assetPath, string group,
            CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.RemoveGroup(assetPath, group), cancellationToken);
        }
    }
}
