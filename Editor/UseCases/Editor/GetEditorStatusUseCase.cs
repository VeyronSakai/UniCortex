using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.UseCases
{
    internal sealed class GetEditorStatusUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IEditorApplication _editorApplication;
        private readonly IDomainReloadDurations _domainReloadDurations;

        public GetEditorStatusUseCase(IMainThreadDispatcher dispatcher, IEditorApplication editorApplication,
            IDomainReloadDurations domainReloadDurations)
        {
            _dispatcher = dispatcher;
            _editorApplication = editorApplication;
            _domainReloadDurations = domainReloadDurations;
        }

        public async Task<GetEditorStatusResponse> ExecuteAsync(CancellationToken cancellationToken)
        {
            return await _dispatcher.RunOnMainThreadAsync(
                () => new GetEditorStatusResponse(_editorApplication.IsPlaying, _editorApplication.IsPaused,
                    _editorApplication.IsPlayingOrWillChangePlaymode, _domainReloadDurations.LastMilliseconds,
                    _domainReloadDurations.FastestMilliseconds), cancellationToken);
        }
    }
}
