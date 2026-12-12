using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/snapshot/remove.
    /// </summary>
    [Serializable]
    public class RemoveAudioMixerSnapshotRequest
    {
        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;

        /// <summary>
        /// Name of the snapshot to remove. The last snapshot cannot be removed.
        /// </summary>
        public string snapshot;
    }
}
