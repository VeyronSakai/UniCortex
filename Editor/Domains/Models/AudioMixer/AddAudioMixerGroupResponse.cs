using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/group/add.
    /// </summary>
    [Serializable]
    public class AddAudioMixerGroupResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        /// <summary>
        /// Path of the new group (e.g. "Master/Music").
        /// </summary>
        public string path;

        public AddAudioMixerGroupResponse(bool success, string path)
        {
            this.success = success;
            this.path = path;
        }
    }
}
