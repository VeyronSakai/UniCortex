using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Routes an AudioSource to a group of an AudioMixer on the main thread.
    /// </summary>
    internal sealed class SetAudioSourceOutputUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public SetAudioSourceOutputUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Routes the AudioSource at componentIndex of the GameObject to the group.
        /// </summary>
        public async Task ExecuteAsync(int instanceId, int componentIndex, string assetPath, string group,
            CancellationToken cancellationToken = default)
        {
            await _dispatcher.RunOnMainThreadAsync(
                () => _operations.SetAudioSourceOutput(instanceId, componentIndex, assetPath, group),
                cancellationToken);
        }
    }
}
