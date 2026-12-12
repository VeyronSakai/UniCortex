using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /audio-mixer/group/remove.
    /// </summary>
    [Serializable]
    public class RemoveAudioMixerGroupResponse
    {
        /// <summary>
        /// Always true; failures are returned as errors.
        /// </summary>
        public bool success;

        /// <summary>
        /// Paths of the removed groups: the group and its descendants.
        /// </summary>
        public string[] removedPaths;

        public RemoveAudioMixerGroupResponse(bool success, string[] removedPaths)
        {
            this.success = success;
            this.removedPaths = removedPaths;
        }
    }
}
