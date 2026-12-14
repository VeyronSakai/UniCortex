using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class GetComponentPropertiesRequest
    {
        public int instanceId;
        public string componentType;
        public string assemblyName;
        public int componentIndex;

        /// <summary>
        /// How many levels of children of arrays and nested serializable values to list. Null lists every level.
        /// </summary>
        public int? depth;
    }
}
