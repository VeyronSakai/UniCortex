using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// An exposed parameter of a mixer, as listed by GET /audio-mixer.
    /// </summary>
    [Serializable]
    public class AudioMixerExposedParameterEntry
    {
        /// <summary>
        /// Name scripts use with AudioMixer.SetFloat / GetFloat.
        /// </summary>
        public string name;

        /// <summary>
        /// Path of the group the parameter belongs to. Empty when it cannot be found.
        /// </summary>
        public string groupPath;

        /// <summary>
        /// Index of the effect the parameter belongs to, or -1 for a group parameter (volume or pitch).
        /// </summary>
        public int effectIndex;

        /// <summary>
        /// <see cref="AudioMixerParameters.Volume"/>, <see cref="AudioMixerParameters.Pitch"/>,
        /// <see cref="AudioMixerParameters.Mix"/>, an effect parameter name, or <see cref="AudioMixerParameters.Other"/>.
        /// </summary>
        public string parameter;

        public AudioMixerExposedParameterEntry(string name, string groupPath, int effectIndex, string parameter)
        {
            this.name = name;
            this.groupPath = groupPath;
            this.effectIndex = effectIndex;
            this.parameter = parameter;
        }
    }
}
