using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class SetComponentPropertyRequest
    {
        public int instanceId;
        public string componentType;
        public string assemblyName;

        /// <summary>
        /// Index among the components of the same type on the GameObject. Defaults to 0 when left out.
        /// </summary>
        public int componentIndex;

        public string propertyPath;
        public string value;
    }
}
