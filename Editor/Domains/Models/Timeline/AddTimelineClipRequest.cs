using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class AddTimelineClipRequest
    {
        public int instanceId;
        public int trackIndex;
        public double start;

        /// <summary>
        /// Length of the clip in seconds. 0 or less keeps the default length of the track's new clip.
        /// </summary>
        public double duration;

        /// <summary>
        /// Display name of the clip. Empty keeps the default name.
        /// </summary>
        public string clipName;
    }
}
