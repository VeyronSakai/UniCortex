using System;
using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class GameObjectSearchResult
    {
        public string name;
        public int instanceId;
        public bool activeSelf;
        public string tag;
        public int layer;
        public bool isStatic;
        public int hideFlags;
        public List<string> components;
        public string sceneName;

        /// <summary>
        /// The Hierarchy path from the scene root, such as "Canvas/Panel/Button".
        /// </summary>
        public string path;

        public GameObjectSearchResult(string name, int instanceId, bool activeSelf, string tag, int layer,
            bool isStatic, int hideFlags, List<string> components, string sceneName, string path)
        {
            this.name = name;
            this.instanceId = instanceId;
            this.activeSelf = activeSelf;
            this.tag = tag;
            this.layer = layer;
            this.isStatic = isStatic;
            this.hideFlags = hideFlags;
            this.components = components;
            this.sceneName = sceneName;
            this.path = path;
        }
    }
}
