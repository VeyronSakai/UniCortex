using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/group/rename.
    /// </summary>
    [Serializable]
    public class RenameAudioMixerGroupRequest
    {
        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;

        /// <summary>
        /// Path or name of the group to rename.
        /// </summary>
        public string group;

        /// <summary>
        /// New name. Must not contain '/' and must be unique among its siblings.
        /// </summary>
        public string newName;
    }
}
