using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface IComponentOperations
    {
        void AddComponent(int instanceId, string componentType, string assemblyName);
        void RemoveComponent(int instanceId, string componentType, string assemblyName, int componentIndex);
        /// <summary>
        /// Lists the properties of the component, expanding arrays and nested serializable values down to depth
        /// levels (every level when depth is null).
        /// </summary>
        GetComponentPropertiesResponse GetProperties(int instanceId, string componentType, string assemblyName,
            int componentIndex, int? depth);
        /// <summary>
        /// Sets the property of the component at componentIndex among the components of the same type.
        /// </summary>
        void SetProperty(int instanceId, string componentType, string assemblyName, int componentIndex,
            string propertyPath, string value);
    }
}
