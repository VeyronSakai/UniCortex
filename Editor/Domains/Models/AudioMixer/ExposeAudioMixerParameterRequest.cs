using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/parameter/expose.
    /// </summary>
    [Serializable]
    public class ExposeAudioMixerParameterRequest
    {
        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;

        /// <summary>
        /// Path or name of the group.
        /// </summary>
        public string group;

        /// <summary>
        /// Index of the effect whose parameter is exposed, or -1 for a group parameter (volume or pitch).
        /// </summary>
        public int effectIndex = -1;

        /// <summary>
        /// <see cref="AudioMixerParameters.Volume"/> or <see cref="AudioMixerParameters.Pitch"/> without an effect;
        /// with an effect, a parameter name of the effect or <see cref="AudioMixerParameters.Mix"/>.
        /// </summary>
        public string parameter;

        /// <summary>
        /// Name scripts will use with AudioMixer.SetFloat / GetFloat. Must be unique in the mixer.
        /// </summary>
        public string exposedName;
    }
}
