using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/parameter/value.
    /// </summary>
    [Serializable]
    public class SetAudioMixerParameterValueResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        /// <summary>
        /// Name of the snapshot the value was set in.
        /// </summary>
        public string snapshot;

        /// <summary>
        /// The value set in the snapshot.
        /// </summary>
        public float value;

        public SetAudioMixerParameterValueResponse(bool success, string snapshot, float value)
        {
            this.success = success;
            this.snapshot = snapshot;
            this.value = value;
        }
    }
}
