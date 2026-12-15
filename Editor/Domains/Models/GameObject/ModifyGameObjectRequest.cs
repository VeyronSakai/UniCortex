using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class ModifyGameObjectRequest
    {
        public int instanceId;
        public string? name;
        public bool? activeSelf;
        public string? tag;
        public int? layer;
        public int? parentInstanceId;
        public int? siblingIndex;

        /// <summary>
        /// Whether reparenting keeps the world transform. Null means true, as when reparenting in the Hierarchy
        /// window.
        /// </summary>
        public bool? worldPositionStays;
    }
}
