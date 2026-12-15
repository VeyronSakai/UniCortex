using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class DragMouseRequest
    {
        // Start of the drag.
        public float? fromX;
        public float? fromY;
        public int? fromInstanceId;

        // End of the drag.
        public float? toX;
        public float? toY;
        public int? toInstanceId;

        public string button;
        /// <summary>
        /// Seconds to move from the start to the end.
        /// </summary>
        public float? duration;
    }
}
