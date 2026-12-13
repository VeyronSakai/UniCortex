using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Sets a group or effect parameter of an AudioMixer in a snapshot on the main thread.
    /// </summary>
    internal sealed class SetAudioMixerParameterValueUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public SetAudioMixerParameterValueUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Sets the value and returns the snapshot and the value stored.
        /// </summary>
        public async Task<SetAudioMixerParameterValueResponse> ExecuteAsync(string assetPath, string group,
            int effectIndex, string parameter, float value, string snapshot,
            CancellationToken cancellationToken = default)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => _operations.SetParameterValue(assetPath, group, effectIndex, parameter, value, snapshot),
                cancellationToken);
        }
    }
}
