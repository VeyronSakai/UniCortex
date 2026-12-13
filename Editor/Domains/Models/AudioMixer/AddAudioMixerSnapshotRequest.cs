using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/snapshot/add.
    /// </summary>
    [Serializable]
    public class AddAudioMixerSnapshotRequest
    {
        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;

        /// <summary>
        /// Name of the new snapshot. Must be unique in the mixer.
        /// </summary>
        public string name;

        /// <summary>
        /// Name of the snapshot whose values are copied. Empty means the start snapshot.
        /// </summary>
        public string copyFrom;
    }
}
