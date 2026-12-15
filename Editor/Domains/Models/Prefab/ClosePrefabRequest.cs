using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class ClosePrefabRequest
    {
        /// <summary>
        /// Drops the unsaved changes of the Prefab instead of failing while it has any.
        /// </summary>
        public bool discardChanges;
    }
}
