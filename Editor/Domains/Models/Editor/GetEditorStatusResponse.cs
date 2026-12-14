using System;

#nullable enable

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class GetEditorStatusResponse
    {
        public bool isPlaying;
        public bool isPaused;

        // Where the Editor is heading: true while it enters play mode (e.g. while scripts compile first), and false
        // once it is asked to exit play mode, while isPlaying is still true.
        public bool isPlayingOrWillChangePlaymode;

        // How long the last domain reload took, and the fastest one since the Editor started, in milliseconds.
        // 0 until a reload has been measured (none since the Editor started).
        public long lastDomainReloadMilliseconds;
        public long fastestDomainReloadMilliseconds;

        public GetEditorStatusResponse(bool isPlaying, bool isPaused, bool isPlayingOrWillChangePlaymode,
            long lastDomainReloadMilliseconds = 0, long fastestDomainReloadMilliseconds = 0)
        {
            this.isPlaying = isPlaying;
            this.isPaused = isPaused;
            this.isPlayingOrWillChangePlaymode = isPlayingOrWillChangePlaymode;
            this.lastDomainReloadMilliseconds = lastDomainReloadMilliseconds;
            this.fastestDomainReloadMilliseconds = fastestDomainReloadMilliseconds;
        }
    }
}
