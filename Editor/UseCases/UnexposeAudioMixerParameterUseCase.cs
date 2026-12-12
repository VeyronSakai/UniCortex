using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Unexposes a parameter of an AudioMixer on the main thread.
    /// </summary>
    internal sealed class UnexposeAudioMixerParameterUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IAudioMixerOperations _operations;

        public UnexposeAudioMixerParameterUseCase(IMainThreadDispatcher dispatcher, IAudioMixerOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Unexposes the parameter exposed under exposedName.
        /// </summary>
        public async Task ExecuteAsync(string assetPath, string exposedName,
            CancellationToken cancellationToken = default)
        {
            await _dispatcher.RunOnMainThreadAsync(
                () => _operations.UnexposeParameter(assetPath, exposedName), cancellationToken);
        }
    }
}
