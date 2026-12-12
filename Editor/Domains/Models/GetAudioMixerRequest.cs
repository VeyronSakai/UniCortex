using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Query parameters of GET /audio-mixer.
    /// </summary>
    [Serializable]
    public class GetAudioMixerRequest
    {
        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;
    }
}
