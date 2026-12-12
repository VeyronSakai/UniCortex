using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class GetHierarchyRequest
    {
        /// <summary>
        /// Returns only the subtree of this GameObject. Null returns every loaded scene (or the Prefab in Prefab
        /// Mode).
        /// </summary>
        public int? parentInstanceId;

        /// <summary>
        /// How many levels to list below the top-level GameObjects (the scene roots, or parentInstanceId).
        /// 0 lists the top-level GameObjects only. Null lists every level.
        /// </summary>
        public int? depth;
    }
}
