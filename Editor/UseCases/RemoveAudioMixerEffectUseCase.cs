using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Removes an effect from a group of an AudioMixer on the main thread.
    /// </summary>
    internal sealed class RemoveAudioMixerEffectUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public RemoveAudioMixerEffectUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Removes the effect and returns its type.
        /// </summary>
        public async Task<string> ExecuteAsync(string assetPath, string group, int effectIndex,
            CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.RemoveEffect(assetPath, group, effectIndex), cancellationToken);
        }
    }
}
