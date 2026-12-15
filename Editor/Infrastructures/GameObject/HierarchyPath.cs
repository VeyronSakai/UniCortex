using System.Text;
using UnityEngine;
using UnityEngine.Pool;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Builds the Hierarchy path of a GameObject, such as "Canvas/Panel/Button".
    /// </summary>
    internal static class HierarchyPath
    {
        private const char Separator = '/';

        /// <summary>
        /// Reused by every call, which all run on the main thread, so that a call allocates only the path.
        /// </summary>
        private static readonly StringBuilder s_builder = new StringBuilder();

        /// <summary>
        /// Returns the names from the scene root down to the transform, joined with "/".
        /// It is called for every GameObject of a search, so the list of the names is pooled. Main thread only.
        /// </summary>
        public static string Of(Transform transform)
        {
            using (ListPool<string>.Get(out var names))
            {
                // The names are collected from the transform up to the root.
                for (var current = transform; current != null; current = current.parent)
                {
                    names.Add(current.name);
                }

                if (names.Count == 1)
                {
                    return names[0];
                }

                s_builder.Clear();
                for (var i = names.Count - 1; i >= 0; i--)
                {
                    s_builder.Append(names[i]);
                    if (i > 0)
                    {
                        s_builder.Append(Separator);
                    }
                }

                return s_builder.ToString();
            }
        }
    }
}
