using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// A parameter of a mixer effect, as listed by GET /audio-mixer.
    /// </summary>
    [Serializable]
    public class AudioMixerEffectParameterEntry
    {
        /// <summary>
        /// Parameter name (e.g. "Cutoff freq"), or <see cref="AudioMixerParameters.Mix"/>.
        /// </summary>
        public string name;

        /// <summary>
        /// Value, one per snapshot in the order of the snapshots. Values are as AudioMixer.SetFloat takes them.
        /// </summary>
        public float[] values;

        /// <summary>
        /// Smallest value.
        /// </summary>
        public float min;

        /// <summary>
        /// Largest value.
        /// </summary>
        public float max;

        /// <summary>
        /// Units the Audio Mixer window shows the value in (e.g. "Hz", "ms", "%").
        /// </summary>
        public string units;

        /// <summary>
        /// The Audio Mixer window shows the value multiplied by this in <see cref="units"/>
        /// (e.g. 1000 for a value in seconds shown in ms).
        /// </summary>
        public float displayScale;

        public AudioMixerEffectParameterEntry(string name, float[] values, float min, float max, string units,
            float displayScale)
        {
            this.name = name;
            this.values = values;
            this.min = min;
            this.max = max;
            this.units = units;
            this.displayScale = displayScale;
        }
    }
}
