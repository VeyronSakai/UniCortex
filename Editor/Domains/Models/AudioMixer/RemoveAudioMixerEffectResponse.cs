using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/effect/remove.
    /// </summary>
    [Serializable]
    public class RemoveAudioMixerEffectResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        /// <summary>
        /// Type of the removed effect.
        /// </summary>
        public string effect;

        public RemoveAudioMixerEffectResponse(bool success, string effect)
        {
            this.success = success;
            this.effect = effect;
        }
    }
}
