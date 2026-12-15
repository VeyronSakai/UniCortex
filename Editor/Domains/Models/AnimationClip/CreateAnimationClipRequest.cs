using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class CreateAnimationClipRequest
    {
        public string assetPath;
        public bool loop;

        /// <summary>
        /// Frames per second of the clip. 0 or less means 60.
        /// </summary>
        public float frameRate;
    }
}
