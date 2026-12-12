using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/snapshot/remove.
    /// </summary>
    [Serializable]
    public class RemoveAudioMixerSnapshotResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        /// <summary>
        /// Name of the start snapshot after the removal.
        /// </summary>
        public string startSnapshot;

        public RemoveAudioMixerSnapshotResponse(bool success, string startSnapshot)
        {
            this.success = success;
            this.startSnapshot = startSnapshot;
        }
    }
}
