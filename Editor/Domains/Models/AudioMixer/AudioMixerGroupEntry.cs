using System;
using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// A group of a mixer, as listed by GET /audio-mixer.
    /// </summary>
    [Serializable]
    public class AudioMixerGroupEntry
    {
        /// <summary>
        /// Group name.
        /// </summary>
        public string name;

        /// <summary>
        /// Path from the master group (e.g. "Master/Music").
        /// </summary>
        public string path;

        /// <summary>
        /// Volume in dB, one value per snapshot in the order of the snapshots.
        /// </summary>
        public float[] volume;

        /// <summary>
        /// Pitch (1 is 100%), one value per snapshot in the order of the snapshots.
        /// </summary>
        public float[] pitch;

        /// <summary>
        /// Effects in processing order, including the Attenuation effect that applies the volume.
        /// </summary>
        public List<AudioMixerEffectEntry> effects;

        public AudioMixerGroupEntry(string name, string path, float[] volume, float[] pitch,
            List<AudioMixerEffectEntry> effects)
        {
            this.name = name;
            this.path = path;
            this.volume = volume;
            this.pitch = pitch;
            this.effects = effects;
        }
    }
}
