using System.Collections.Generic;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Builds the Hierarchy path of a GameObject, such as "Canvas/Panel/Button".
    /// </summary>
    internal static class HierarchyPath
    {
        /// <summary>
        /// Returns the names from the scene root down to the transform, joined with "/".
        /// </summary>
        public static string Of(Transform transform)
        {
            var names = new List<string>();
            for (var current = transform; current != null; current = current.parent)
            {
                names.Add(current.name);
            }

            names.Reverse();
            return string.Join("/", names);
        }
    }
}
