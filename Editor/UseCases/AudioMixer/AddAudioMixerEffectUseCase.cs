using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Adds an effect to a group of an AudioMixer on the main thread.
    /// </summary>
    internal sealed class AddAudioMixerEffectUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public AddAudioMixerEffectUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Adds the effect and returns its index in the group's effects.
        /// </summary>
        public async Task<int> ExecuteAsync(string assetPath, string group, string effect, int index,
            string sendTargetGroup, int sendTargetEffectIndex, CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.AddEffect(assetPath, group, effect, index, sendTargetGroup, sendTargetEffectIndex),
                cancellationToken);
        }
    }
}
