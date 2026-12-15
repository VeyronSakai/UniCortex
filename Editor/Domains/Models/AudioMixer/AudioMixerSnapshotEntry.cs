using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// A snapshot of a mixer, as listed by GET /audio-mixer.
    /// </summary>
    [Serializable]
    public class AudioMixerSnapshotEntry
    {
        public string name;

        /// <summary>
        /// Whether the mixer starts in this snapshot.
        /// </summary>
        public bool isStartSnapshot;

        public AudioMixerSnapshotEntry(string name, bool isStartSnapshot)
        {
            this.name = name;
            this.isStartSnapshot = isStartSnapshot;
        }
    }
}
