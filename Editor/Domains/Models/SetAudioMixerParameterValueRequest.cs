using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/parameter/value.
    /// </summary>
    [Serializable]
    public class SetAudioMixerParameterValueRequest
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
        /// Index of the effect whose parameter is set, or -1 for a group parameter (volume or pitch).
        /// </summary>
        public int effectIndex = -1;

        /// <summary>
        /// <see cref="AudioMixerParameters.Volume"/> or <see cref="AudioMixerParameters.Pitch"/> without an effect;
        /// with an effect, a parameter name of the effect or <see cref="AudioMixerParameters.Mix"/>.
        /// </summary>
        public string parameter;

        /// <summary>
        /// The value, as AudioMixer.SetFloat takes it (e.g. dB for volume, 1 for 100% pitch).
        /// </summary>
        public float value;

        /// <summary>
        /// Name of the snapshot to set the value in. Empty means the start snapshot.
        /// </summary>
        public string snapshot;
    }
}
