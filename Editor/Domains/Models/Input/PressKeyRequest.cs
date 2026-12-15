using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class PressKeyRequest
    {
        /// <summary>
        /// Keys pressed together, e.g. ["LeftCtrl", "S"] for Ctrl+S.
        /// </summary>
        public string[] keys;

        /// <summary>
        /// Seconds to keep the keys pressed before releasing them.
        /// </summary>
        public float? holdDuration;
    }
}
