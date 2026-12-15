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
            var childCount = transform.childCount;
            var listsChildren = depth is null or > 0;

            // Sized to the children listed, so that a leaf allocates no array and a parent allocates one once.
            var children = new List<GameObjectNode>(listsChildren ? childCount : 0);
            if (listsChildren)
            {
                for (var i = 0; i < childCount; i++)
                {
                    children.Add(BuildNode(transform.GetChild(i), depth - 1));
                }
            }

            return new GameObjectNode(go.name, go.GetInstanceID(), children, childCount);
        }
    }
}
