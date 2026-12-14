using System;
using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// An effect of a mixer group, as listed by GET /audio-mixer.
    /// </summary>
    [Serializable]
    public class AudioMixerEffectEntry
    {
        /// <summary>
        /// Position in the group's effects, starting at 0.
        /// </summary>
        public int index;

        /// <summary>
        /// Effect type (e.g. "Attenuation", "Lowpass", "Send").
        /// </summary>
        public string name;

        /// <summary>
        /// For a Send effect, path of the group whose effect it sends to. Empty when not sending.
        /// </summary>
        public string sendTargetGroup;

        /// <summary>
        /// For a Send effect, index of the effect it sends to in <see cref="sendTargetGroup"/>. -1 when not sending.
        /// </summary>
        public int sendTargetEffectIndex;

        /// <summary>
        /// Parameters with their values per snapshot. A Send effect, or an effect with wet mixing on, also has
        /// <see cref="AudioMixerParameters.Mix"/>.
        /// </summary>
        public List<AudioMixerEffectParameterEntry> parameters;

        public AudioMixerEffectEntry(int index, string name, string sendTargetGroup, int sendTargetEffectIndex,
            List<AudioMixerEffectParameterEntry> parameters)
        {
            this.index = index;
            this.name = name;
            this.sendTargetGroup = sendTargetGroup;
            this.sendTargetEffectIndex = sendTargetEffectIndex;
            this.parameters = parameters;
        }
    }
}
