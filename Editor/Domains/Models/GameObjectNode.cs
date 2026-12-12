using System;
using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class GameObjectNode
    {
        public string name;
        public int instanceId;
        public List<GameObjectNode> children;

        /// <summary>
        /// The number of children, including the ones left out of children by depth.
        /// </summary>
        public int childCount;

        public GameObjectNode(string name, int instanceId, List<GameObjectNode> children, int childCount)
        {
            this.name = name;
            this.instanceId = instanceId;
            this.children = children;
            this.childCount = childCount;
        }
    }
}
