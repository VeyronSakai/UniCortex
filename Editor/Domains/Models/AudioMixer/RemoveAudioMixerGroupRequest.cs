using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Request body of POST /audio-mixer/group/remove.
    /// </summary>
    [Serializable]
    public class RemoveAudioMixerGroupRequest
    {
        /// <summary>
        /// Asset path of the mixer.
        /// </summary>
        public string assetPath;

        /// <summary>
        /// Path or name of the group to remove with its children. The master group cannot be removed.
        /// </summary>
        public string group;
    }
}
