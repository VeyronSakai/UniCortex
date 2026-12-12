using System;
using System.Collections.Generic;
using System.Linq;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEditor;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class ComponentOperationsAdapter : IComponentOperations
    {
        public void AddComponent(int instanceId, string componentType, string assemblyName)
        {
            var go = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
            if (go == null)
            {
                throw new ArgumentException($"GameObject with instanceId {instanceId} not found.");
            }

            var type = UnityTypeResolver.Resolve<Component>(componentType, assemblyName);
            if (type == null)
            {
                throw new ArgumentException(
                    $"Component type '{componentType}' not found in assembly '{assemblyName}'.");
            }

            Undo.AddComponent(go, type);
        }

        public void RemoveComponent(int instanceId, string componentType, string assemblyName, int componentIndex)
        {
            var component = FindComponent(instanceId, componentType, assemblyName, componentIndex);
            Undo.DestroyObjectImmediate(component);
        }

        /// <inheritdoc />
        public GetComponentPropertiesResponse GetProperties(int instanceId, string componentType,
            string assemblyName, int componentIndex, int? depth)
        {
            var component = FindComponent(instanceId, componentType, assemblyName, componentIndex);
            var serializedObject = new SerializedObject(component);
            var properties = SerializedPropertyEntryFactory.CreateAll(serializedObject, depth);
            return new GetComponentPropertiesResponse(component.GetType().FullName, properties);
        }

        /// <inheritdoc />
        public void SetProperty(int instanceId, string componentType, string assemblyName, int componentIndex,
            string propertyPath, string value)
        {
            var component = FindComponent(instanceId, componentType, assemblyName, componentIndex);

            // Use SerializedObject/SerializedProperty to modify the component
            // so that the change is recorded by the Undo system.
            var serializedObject = new SerializedObject(component);
            var property = serializedObject.FindProperty(propertyPath);

            if (property == null)
            {
                throw new ArgumentException(
                    $"Property '{propertyPath}' not found on component '{componentType}'.");
            }

            SerializedPropertyValueParser.ApplyValue(property, value);
            serializedObject.ApplyModifiedProperties();
        }

        /// <summary>
        /// Finds the component at componentIndex among the components of the type on the GameObject.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// The GameObject, the type or the component is not found, or componentIndex is out of range.
        /// </exception>
        private static Component FindComponent(int instanceId, string componentType, string assemblyName,
            int componentIndex)
        {
            var go = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
            if (go == null)
            {
                throw new ArgumentException($"GameObject with instanceId {instanceId} not found.");
            }

            var type = UnityTypeResolver.Resolve<Component>(componentType, assemblyName);
            if (type == null)
            {
                throw new ArgumentException(
                    $"Component type '{componentType}' not found in assembly '{assemblyName}'.");
            }

            var components = go.GetComponents<Component>()
                .Where(c => c != null && c.GetType() == type)
                .ToArray();

            if (components.Length == 0)
            {
                throw new ArgumentException(
                    $"Component '{componentType}' not found on GameObject {instanceId}.");
            }

            if (componentIndex < 0 || componentIndex >= components.Length)
            {
                throw new ArgumentException(
                    $"componentIndex {componentIndex} out of range. Found {components.Length} component(s) of type '{componentType}'.");
            }

            return components[componentIndex];
        }
    }
}
