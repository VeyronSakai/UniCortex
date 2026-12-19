using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Inverse of <see cref="SerializedPropertyValueConverter.ToValueString"/>.
    /// Parses a string representation and writes the value back into a <see cref="SerializedProperty"/>.
    /// </summary>
    internal static class SerializedPropertyValueParser
    {
        private const string RecorderNamespace = "UnityEditor.Recorder";

        /// <summary>
        /// Parses <paramref name="value"/> according to the <see cref="SerializedProperty.propertyType"/>
        /// and writes the result into <paramref name="property"/>.
        /// The caller is responsible for calling <c>SerializedObject.ApplyModifiedProperties()</c> afterwards.
        /// </summary>
        public static void ApplyValue(SerializedProperty property, string value)
        {
            EnsureNotRecorderObject(property.serializedObject.targetObject);

            switch (property.propertyType)
            {
                // LayerMask is stored as int internally in SerializedProperty.
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.LayerMask:
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture,
                            out var intVal))
                        property.intValue = intVal;
                    else
                        throw new ArgumentException(
                            $"Cannot parse '{value}' as int for property '{property.propertyPath}'.");
                    break;

                // The size of an array (e.g. "m_List.Array.size"). Setting it resizes the array.
                case SerializedPropertyType.ArraySize:
                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var size) ||
                        size < 0)
                    {
                        throw new ArgumentException(
                            $"Cannot parse '{value}' as an array size (0 or greater) for property " +
                            $"'{property.propertyPath}'.");
                    }

                    property.intValue = size;
                    break;

                case SerializedPropertyType.Boolean:
                    property.boolValue = ParseBoolean(value);
                    break;

                case SerializedPropertyType.Float:
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture,
                            out var floatVal))
                        property.floatValue = floatVal;
                    else
                        throw new ArgumentException(
                            $"Cannot parse '{value}' as float for property '{property.propertyPath}'.");
                    break;

                case SerializedPropertyType.String:
                    property.stringValue = value;
                    break;

                case SerializedPropertyType.Enum:
                    ApplyEnumValue(property, value);
                    break;

                case SerializedPropertyType.Vector2:
                {
                    var f = ParseFloats(StripParentheses(value), 2);
                    property.vector2Value = new Vector2(f[0], f[1]);
                    break;
                }

                case SerializedPropertyType.Vector3:
                {
                    var f = ParseFloats(StripParentheses(value), 3);
                    property.vector3Value = new Vector3(f[0], f[1], f[2]);
                    break;
                }

                case SerializedPropertyType.Vector4:
                {
                    var f = ParseFloats(StripParentheses(value), 4);
                    property.vector4Value = new Vector4(f[0], f[1], f[2], f[3]);
                    break;
                }

                case SerializedPropertyType.Color:
                {
                    var f = ParseFloats(StripParentheses(value), 4);
                    property.colorValue = new Color(f[0], f[1], f[2], f[3]);
                    break;
                }

                case SerializedPropertyType.Quaternion:
                {
                    var f = ParseFloats(StripParentheses(value), 4);
                    property.quaternionValue = new Quaternion(f[0], f[1], f[2], f[3]);
                    break;
                }

                case SerializedPropertyType.Rect:
                {
                    var f = ParseFloats(StripParentheses(value), 4);
                    property.rectValue = new Rect(f[0], f[1], f[2], f[3]);
                    break;
                }

                case SerializedPropertyType.RectInt:
                {
                    var n = ParseInts(StripParentheses(value), 4);
                    property.rectIntValue = new RectInt(n[0], n[1], n[2], n[3]);
                    break;
                }

                // Accepts two formats:
                //   Nested: "(center:(cx, cy, cz), size:(sx, sy, sz))"
                //   Flat:   "cx, cy, cz, sx, sy, sz"
                case SerializedPropertyType.Bounds:
                {
                    var stripped = StripParentheses(value);
                    float[] cf, sf;
                    if (stripped.IndexOf("center:", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var centerStr = ExtractNestedGroup(stripped, "center");
                        var sizeStr = ExtractNestedGroup(stripped, "size");
                        cf = ParseFloats(centerStr, 3);
                        sf = ParseFloats(sizeStr, 3);
                    }
                    else
                    {
                        // Flat format — first 3 values are center, last 3 are size.
                        var f = ParseFloats(stripped, 6);
                        cf = new[] { f[0], f[1], f[2] };
                        sf = new[] { f[3], f[4], f[5] };
                    }

                    property.boundsValue = new Bounds(
                        new Vector3(cf[0], cf[1], cf[2]),
                        new Vector3(sf[0], sf[1], sf[2]));
                    break;
                }

                // Accepts two formats:
                //   Nested: "(position:(px, py, pz), size:(sx, sy, sz))"
                //   Flat:   "px, py, pz, sx, sy, sz"
                case SerializedPropertyType.BoundsInt:
                {
                    var stripped = StripParentheses(value);
                    int[] pn, sn;
                    if (stripped.IndexOf("position:", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var posStr = ExtractNestedGroup(stripped, "position");
                        var sizeStr = ExtractNestedGroup(stripped, "size");
                        pn = ParseInts(posStr, 3);
                        sn = ParseInts(sizeStr, 3);
                    }
                    else
                    {
                        var n = ParseInts(stripped, 6);
                        pn = new[] { n[0], n[1], n[2] };
                        sn = new[] { n[3], n[4], n[5] };
                    }

                    property.boundsIntValue = new BoundsInt(
                        new Vector3Int(pn[0], pn[1], pn[2]),
                        new Vector3Int(sn[0], sn[1], sn[2]));
                    break;
                }

                case SerializedPropertyType.Vector2Int:
                {
                    var n = ParseInts(StripParentheses(value), 2);
                    property.vector2IntValue = new Vector2Int(n[0], n[1]);
                    break;
                }

                case SerializedPropertyType.Vector3Int:
                {
                    var n = ParseInts(StripParentheses(value), 3);
                    property.vector3IntValue = new Vector3Int(n[0], n[1], n[2]);
                    break;
                }

                case SerializedPropertyType.Hash128:
                    property.hash128Value = Hash128.Parse(value);
                    break;

                case SerializedPropertyType.ObjectReference:
                case SerializedPropertyType.ExposedReference:
                    ApplyObjectReference(property, value);
                    break;

                default:
                    throw new ArgumentException(
                        $"Unsupported property type '{property.propertyType}' for property '{property.propertyPath}'.");
            }
        }

        /// <summary>
        /// Removes the outermost parentheses if present.
        /// e.g. "(1, 2, 3)" → "1, 2, 3",  "1, 2" → "1, 2"  (no-op)
        /// </summary>
        private static string StripParentheses(string s)
        {
            s = s.Trim();
            if (s.Length >= 2 && s[0] == '(' && s[s.Length - 1] == ')')
                s = s.Substring(1, s.Length - 2);
            return s;
        }

        /// <summary>
        /// Splits a comma-separated string into <paramref name="count"/> floats.
        /// Each segment may have a label prefix (e.g. "x:1") which is stripped before parsing.
        /// </summary>
        private static float[] ParseFloats(string s, int count)
        {
            var parts = s.Split(',');
            if (parts.Length < count)
                throw new ArgumentException(
                    $"Expected {count} values but found {parts.Length} in '{s}'.");

            var result = new float[count];
            for (var i = 0; i < count; i++)
            {
                var part = StripLabel(parts[i]);
                if (!float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture,
                        out result[i]))
                    throw new ArgumentException($"Cannot parse '{part}' as float.");
            }

            return result;
        }

        /// <summary>
        /// Splits a comma-separated string into <paramref name="count"/> ints.
        /// Each segment may have a label prefix (e.g. "x:1") which is stripped before parsing.
        /// </summary>
        private static int[] ParseInts(string s, int count)
        {
            var parts = s.Split(',');
            if (parts.Length < count)
                throw new ArgumentException(
                    $"Expected {count} values but found {parts.Length} in '{s}'.");

            var result = new int[count];
            for (var i = 0; i < count; i++)
            {
                var part = StripLabel(parts[i]);
                if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture,
                        out result[i]))
                    throw new ArgumentException($"Cannot parse '{part}' as int.");
            }

            return result;
        }

        /// <summary>
        /// Removes a label prefix from a single value segment.
        /// e.g. "x:1" → "1",  "  w:3.5 " → "3.5",  "42" → "42"  (no-op)
        /// </summary>
        private static string StripLabel(string part)
        {
            part = part.Trim();
            var colonIdx = part.IndexOf(':');
            if (colonIdx >= 0)
                part = part.Substring(colonIdx + 1).Trim();
            return part;
        }

        private static bool ParseBoolean(string value)
        {
            if (bool.TryParse(value, out var boolVal))
                return boolVal;
            if (value == "1") return true;
            if (value == "0") return false;
            throw new ArgumentException($"Cannot parse '{value}' as boolean.");
        }

        /// <summary>
        /// Sets an enum property. Tries numeric index first (e.g. "2"),
        /// then falls back to case-insensitive display name lookup (e.g. "Beta").
        /// </summary>
        private static void ApplyEnumValue(SerializedProperty property, string value)
        {
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture,
                    out var enumIdx))
            {
                property.enumValueIndex = enumIdx;
                return;
            }

            var names = property.enumDisplayNames;
            for (var i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], value, StringComparison.OrdinalIgnoreCase))
                {
                    property.enumValueIndex = i;
                    return;
                }
            }

            throw new ArgumentException(
                $"Cannot parse '{value}' as enum for property '{property.propertyPath}'. Valid names: {string.Join(", ", names)}");
        }

        /// <summary>
        /// Writes an object reference (ObjectReference or ExposedReference) resolved from a string value.
        /// Accepts: "null" to clear, an integer instanceId, an asset path (e.g. "Assets/..."), or an asset GUID.
        /// When the resolved object does not match the field type, a matching candidate is picked instead:
        /// a component on the GameObject (or on the prefab root), or a sub-asset stored in the same asset file.
        /// Throws when no candidate is accepted by the field, instead of silently leaving it unchanged.
        /// </summary>
        private static void ApplyObjectReference(SerializedProperty property, string value)
        {
            if (string.Equals(value, "null", StringComparison.OrdinalIgnoreCase))
            {
                SetReference(property, null);
                return;
            }

            var candidates = ResolveCandidates(property, value);
            foreach (var candidate in candidates)
            {
                SetReference(property, candidate);

                // Unity silently rejects objects whose type does not match the field, leaving null.
                if (GetReference(property) == candidate)
                {
                    return;
                }
            }

            throw new ArgumentException(
                $"Cannot assign '{value}' to property '{property.propertyPath}': the object does not match the field type.");
        }

        private static List<UnityEngine.Object> ResolveCandidates(SerializedProperty property, string value)
        {
            var candidates = new List<UnityEngine.Object>();

            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var instanceId))
            {
                var obj = EditorUtility.InstanceIDToObject(instanceId);
                if (obj == null)
                {
                    throw new ArgumentException(
                        $"No object found with instanceId {instanceId} for property '{property.propertyPath}'.");
                }

                AddCandidate(candidates, obj);
                return candidates;
            }

            var assetPath = IsGuid(value) ? AssetDatabase.GUIDToAssetPath(value) : value;
            var mainAsset = string.IsNullOrEmpty(assetPath)
                ? null
                : AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (mainAsset == null)
            {
                throw new ArgumentException(
                    $"Cannot resolve '{value}' as an object reference for property '{property.propertyPath}'. " +
                    "Use an instanceId (integer), an asset path (e.g. 'Assets/...'), an asset GUID, or 'null'.");
            }

            AddCandidate(candidates, mainAsset);
            foreach (var subAsset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (subAsset != null && !candidates.Contains(subAsset))
                {
                    candidates.Add(subAsset);
                }
            }

            return candidates;
        }

        /// <summary>
        /// Adds <paramref name="obj"/> and, when it is a GameObject, its components in order.
        /// </summary>
        private static void AddCandidate(List<UnityEngine.Object> candidates, UnityEngine.Object obj)
        {
            candidates.Add(obj);
            if (obj is GameObject gameObject)
            {
                foreach (var component in gameObject.GetComponents<Component>())
                {
                    // Missing scripts are returned as null.
                    if (component != null)
                    {
                        candidates.Add(component);
                    }
                }
            }
        }

        private static bool IsGuid(string value)
        {
            if (value.Length != 32)
            {
                return false;
            }

            foreach (var c in value)
            {
                if (!Uri.IsHexDigit(c))
                {
                    return false;
                }
            }

            return true;
        }

        private static void SetReference(SerializedProperty property, UnityEngine.Object obj)
        {
            if (property.propertyType == SerializedPropertyType.ExposedReference)
            {
                // Resolved through the SerializedObject's context (e.g. a PlayableDirector).
                property.exposedReferenceValue = obj;
            }
            else
            {
                property.objectReferenceValue = obj;
            }
        }

        private static UnityEngine.Object GetReference(SerializedProperty property)
        {
            return property.propertyType == SerializedPropertyType.ExposedReference
                ? property.exposedReferenceValue
                : property.objectReferenceValue;
        }

        /// <summary>
        /// Extracts the content of a labeled, parenthesized group from a nested format string.
        /// Used for Bounds/BoundsInt parsing.
        ///
        /// Example: given "center:(1, 2, 3), size:(4, 5, 6)" with label "center",
        ///          returns "1, 2, 3" (the content inside the parentheses after "center:").
        /// </summary>
        private static string ExtractNestedGroup(string s, string label)
        {
            var labelIdx = s.IndexOf(label + ":", StringComparison.OrdinalIgnoreCase);
            if (labelIdx < 0)
                throw new ArgumentException($"Label '{label}' not found in '{s}'.");

            var afterLabel = s.Substring(labelIdx + label.Length + 1).TrimStart();

            if (afterLabel.Length > 0 && afterLabel[0] == '(')
            {
                // Walk through characters tracking parenthesis depth.
                // When depth returns to 0, we've found the matching ')'.
                // Return the content between the outermost '(' and ')'.
                var depth = 0;
                for (var i = 0; i < afterLabel.Length; i++)
                {
                    if (afterLabel[i] == '(') depth++;
                    else if (afterLabel[i] == ')') depth--;
                    if (depth == 0)
                        return afterLabel.Substring(1, i - 1);
                }
            }

            // Fallback for non-parenthesized values — take until ")," or end of string.
            var commaOrEnd = afterLabel.IndexOf("),", StringComparison.Ordinal);
            return commaOrEnd >= 0 ? afterLabel.Substring(0, commaOrEnd) : afterLabel;
        }

        /// <summary>
        /// Refuses to change an object of the Unity Recorder (e.g. MovieRecorderSettings, or a RecorderClip of a
        /// Timeline): its output path could be set outside the project, and a recording started from Play Mode or a
        /// Timeline would write there without the check that the movie recorder tools make
        /// (MovieRecordingOperationsAdapter). A recorder is set up with those tools instead.
        /// </summary>
        private static void EnsureNotRecorderObject(UnityEngine.Object target)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var ns = type.Namespace;
                if (ns != null && (ns == RecorderNamespace ||
                                   ns.StartsWith(RecorderNamespace + ".", StringComparison.Ordinal)))
                {
                    throw new ArgumentException(
                        $"Objects of the Unity Recorder ({target.GetType().FullName}) cannot be changed with this " +
                        "request, so that recordings stay inside the project. Use the movie recorder tools " +
                        "(e.g. add_movie_recorder) to set up a recorder.");
                }
            }
        }
    }
}
