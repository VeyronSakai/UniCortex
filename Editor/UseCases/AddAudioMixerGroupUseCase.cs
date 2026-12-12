using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Adds a group to an AudioMixer on the main thread.
    /// </summary>
    internal sealed class AddAudioMixerGroupUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public AddAudioMixerGroupUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Adds a child group. An empty parentGroup means the master group.
        /// </summary>
        public async Task<AddAudioMixerGroupResponse> ExecuteAsync(string assetPath, string groupName,
            string parentGroup, CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.AddGroup(assetPath, groupName, parentGroup), cancellationToken);
        }
    }
}
