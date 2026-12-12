using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/effect/add.
    /// </summary>
    [Serializable]
    public class AddAudioMixerEffectResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        /// <summary>
        /// Index of the added effect in the group's effects.
        /// </summary>
        public int effectIndex;

        public AddAudioMixerEffectResponse(bool success, int effectIndex)
        {
            this.success = success;
            this.effectIndex = effectIndex;
        }
    }
}
