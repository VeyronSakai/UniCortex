using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-source/output/set.
    /// </summary>
    [Serializable]
    public class SetAudioSourceOutputRequest
    {
        /// <summary>
        /// Instance ID of the GameObject that has the AudioSource.
        /// </summary>
        public int instanceId;

        /// <summary>
        /// Index of the AudioSource when the GameObject has several.
        /// </summary>
        public int componentIndex;

        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;

        /// <summary>
        /// Path or name of the group to route the AudioSource to.
        /// </summary>
        public string group;
    }
}
