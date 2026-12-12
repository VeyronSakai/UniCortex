using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/group/rename.
    /// </summary>
    [Serializable]
    public class RenameAudioMixerGroupResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        /// <summary>
        /// Path of the group after renaming.
        /// </summary>
        public string path;

        public RenameAudioMixerGroupResponse(bool success, string path)
        {
            this.success = success;
            this.path = path;
        }
    }
}
