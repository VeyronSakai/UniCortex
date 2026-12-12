using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/parameter/expose.
    /// </summary>
    [Serializable]
    public class ExposeAudioMixerParameterResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        public ExposeAudioMixerParameterResponse(bool success)
        {
            this.success = success;
        }
    }
}
