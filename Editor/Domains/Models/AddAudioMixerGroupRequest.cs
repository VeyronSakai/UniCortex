using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/group/add.
    /// </summary>
    [Serializable]
    public class AddAudioMixerGroupRequest
    {
        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;

        /// <summary>
        /// Name of the new group. Must not contain '/' and must be unique among its siblings.
        /// </summary>
        public string groupName;

        /// <summary>
        /// Path or name of the parent group. Empty means the master group.
        /// </summary>
        public string parentGroup;
    }
}
