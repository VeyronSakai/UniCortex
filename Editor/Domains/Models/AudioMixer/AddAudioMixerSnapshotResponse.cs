using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/snapshot/add.
    /// </summary>
    [Serializable]
    public class AddAudioMixerSnapshotResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        /// <summary>
        /// Name of the snapshot the values were copied from.
        /// </summary>
        public string copiedFrom;

        public AddAudioMixerSnapshotResponse(bool success, string copiedFrom)
        {
            this.success = success;
            this.copiedFrom = copiedFrom;
        }
    }
}
