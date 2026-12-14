using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class UnpackPrefabInstanceRequest
    {
        /// <summary>
        /// The outermost root of the prefab instance to unpack.
        /// </summary>
        public int instanceId;

        /// <summary>
        /// A PrefabUnpackModes value. Empty means OutermostRoot.
        /// </summary>
        public string mode = "";
    }
}
