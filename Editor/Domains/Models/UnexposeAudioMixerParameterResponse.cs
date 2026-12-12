using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/parameter/unexpose.
    /// </summary>
    [Serializable]
    public class UnexposeAudioMixerParameterResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        public UnexposeAudioMixerParameterResponse(bool success)
        {
            this.success = success;
        }
    }
}
