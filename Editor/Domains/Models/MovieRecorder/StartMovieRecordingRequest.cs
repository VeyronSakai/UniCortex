using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class StartMovieRecordingRequest
    {
        public int index;

        /// <summary>
        /// Frames per second to record at. 0 or less means RecorderFps.Default (30).
        /// </summary>
        public int fps;
    }
}
