using System.Collections.Generic;
using UniCortex.Editor.Domains.Models;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    internal static class GameObjectNodeBuilder
    {
        /// <summary>
        /// Builds the node of the transform with its descendants down to depth levels below it. 0 lists no children,
        /// and null lists every level. childCount always counts every child.
        /// </summary>
        public static GameObjectNode BuildNode(Transform transform, int? depth)
        {
            var go = transform.gameObject;

            var children = new List<GameObjectNode>();
            if (depth == null || depth.Value > 0)
            {
                for (var i = 0; i < transform.childCount; i++)
                {
                    children.Add(BuildNode(transform.GetChild(i), depth - 1));
                }
            }

            return new GameObjectNode(go.name, go.GetInstanceID(), children, transform.childCount);
        }
    }
}
