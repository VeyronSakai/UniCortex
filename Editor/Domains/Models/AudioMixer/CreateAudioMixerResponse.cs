using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/create.
    /// </summary>
    [Serializable]
    public class CreateAudioMixerResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        /// <summary>
        /// Asset path of the created mixer.
        /// </summary>
        public string assetPath;

        public CreateAudioMixerResponse(bool success, string assetPath)
        {
            this.success = success;
            this.assetPath = assetPath;
        }
    }
}
