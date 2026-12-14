using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-source/output/set.
    /// </summary>
    [Serializable]
    public class SetAudioSourceOutputResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        public SetAudioSourceOutputResponse(bool success)
        {
            this.success = success;
        }
    }
}
