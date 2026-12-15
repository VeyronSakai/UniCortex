using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class ClickMouseRequest
    {
        public float? x;
        public float? y;
        public int? instanceId;
        public string button;

        /// <summary>
        /// Seconds to keep the button pressed before releasing it, e.g. for a long press.
        /// </summary>
        public float? holdDuration;
    }
}
