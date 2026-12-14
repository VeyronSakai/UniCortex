using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Exposes a group or effect parameter of an AudioMixer on the main thread.
    /// </summary>
    internal sealed class ExposeAudioMixerParameterUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public ExposeAudioMixerParameterUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Exposes the parameter under exposedName, or renames it when it is already exposed.
        /// </summary>
        public async Task ExecuteAsync(string assetPath, string group, int effectIndex, string parameter,
            string exposedName, CancellationToken cancellationToken = default)
        {
            await _dispatcher.RunOnMainThreadAsync(
                () => _operations.ExposeParameter(assetPath, group, effectIndex, parameter, exposedName),
                cancellationToken);
        }
    }
}
