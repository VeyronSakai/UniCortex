using System.Collections.Generic;
using UniCortex.Editor.Domains.Models;
using UnityEditor;
using UnityEngine;
using UnityEngine.Pool;

namespace UniCortex.Editor.Infrastructures
{
    internal static class SerializedPropertyEntryFactory
    {
        /// <summary>
        /// The names of the property types listed so far, by their value: Enum.ToString() allocates the name on
        /// every call, and an object has many properties of the same few types. Main thread only.
        /// </summary>
        private static readonly Dictionary<int, string> s_propertyTypeNames = new Dictionary<int, string>();

        /// <summary>
        /// Creates the entry of the property, naming the target of an object reference in its reference.
        /// </summary>
        public static SerializedPropertyEntry Create(SerializedProperty property)
        {
            return new SerializedPropertyEntry(
                property.propertyPath,
                GetTypeName(property.propertyType),
                SerializedPropertyValueConverter.ToValueString(property),
                ToReferenceString(property));
        }

        /// <summary>
        /// Creates the entries of the visible properties of the object. The children of arrays and nested
        /// serializable values are listed after them, with the full paths that FindProperty accepts, down to depth
        /// levels below the top-level properties. Without depth, every level is listed.
        /// </summary>
        public static List<SerializedPropertyEntry> CreateAll(SerializedObject serializedObject, int? depth)
        {
            var entries = new List<SerializedPropertyEntry>();
            var iterator = serializedObject.GetIterator();
            using (HashSetPool<long>.Get(out var listedManagedReferences))
            {
                var enterChildren = true;
                while (iterator.NextVisible(enterChildren))
                {
                    entries.Add(Create(iterator));
                    enterChildren = ShouldListChildren(iterator, depth, listedManagedReferences);
                }
            }

            return entries;
        }

        private static string GetTypeName(SerializedPropertyType type)
        {
            if (!s_propertyTypeNames.TryGetValue((int)type, out var name))
            {
                name = type.ToString();
                s_propertyTypeNames.Add((int)type, name);
            }

            return name;
        }

        /// <summary>
        /// Whether to list the children of the property. Only arrays and nested serializable values (Generic) and
        /// [SerializeReference] values have children worth listing. Strings, vectors, colors and the like already
        /// show their whole value.
        /// </summary>
        private static bool ShouldListChildren(SerializedProperty property, int? depth,
            HashSet<long> listedManagedReferences)
        {
            // The top-level properties have depth 0.
            if (depth != null && property.depth >= depth.Value)
            {
                return false;
            }

            switch (property.propertyType)
            {
                case SerializedPropertyType.Generic:
                    return true;
                case SerializedPropertyType.ManagedReference:
                    // A [SerializeReference] value can be referenced from several places, and from itself (a cycle),
                    // which the iterator would follow forever. List its children only the first time.
                    return listedManagedReferences.Add(property.managedReferenceId);
                default:
                    return false;
            }
        }

        /// <summary>
        /// Names the target of an object reference so that it can be identified, since the value of a scene object
        /// is only its instanceId. Returns "Missing" when the target no longer exists, and null for other properties
        /// and for references that are not set.
        /// </summary>
        private static string ToReferenceString(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.ObjectReference:
                    var target = property.objectReferenceValue;
                    if (target != null)
                    {
                        return FormatTarget(target);
                    }

                    // A reference whose target was destroyed or cannot be loaded keeps its instanceId.
                    return property.objectReferenceInstanceIDValue != 0 ? "Missing" : null;
                case SerializedPropertyType.ExposedReference:
                    var exposedTarget = property.exposedReferenceValue;
                    return exposedTarget != null ? FormatTarget(exposedTarget) : null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Formats the target as its location and type: "Assets/Foo.mat (Type)" for a main asset,
        /// "Assets/Foo.prefab: Root/Child (Type)" for an object inside an asset, and "Root/Child (Type)" for a scene
        /// object.
        /// </summary>
        private static string FormatTarget(Object target)
        {
            var typeName = target.GetType().FullName;
            var assetPath = AssetDatabase.GetAssetPath(target);
            if (!string.IsNullOrEmpty(assetPath) && AssetDatabase.IsMainAsset(target))
            {
                return $"{assetPath} ({typeName})";
            }

            // A GameObject or a component is named by its hierarchy path, anything else (e.g. a sub-asset) by its name.
            var gameObject = GetGameObject(target);
            var pathOrName = gameObject != null ? HierarchyPath.Of(gameObject.transform) : target.name;
            return string.IsNullOrEmpty(assetPath)
                ? $"{pathOrName} ({typeName})"
                : $"{assetPath}: {pathOrName} ({typeName})";
        }

        private static GameObject GetGameObject(Object obj)
        {
            switch (obj)
            {
                case GameObject gameObject:
                    return gameObject;
                case Component component:
                    return component.gameObject;
                default:
                    return null;
            }
        }
    }
}
