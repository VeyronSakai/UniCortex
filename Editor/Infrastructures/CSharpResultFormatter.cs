using System;
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Turns the value returned by code run with /csharp/execute into text for the caller.
    /// </summary>
    internal static class CSharpResultFormatter
    {
        /// <summary>
        /// Returns a string as it is, and any other value as JSON: numbers and booleans as they are, a
        /// UnityEngine.Object as its name, type and instance ID, a collection as an array, a value that JsonUtility
        /// serializes as its JSON, and anything else as its ToString() in a JSON string.
        /// </summary>
        public static string Format(object value)
        {
            return value is string text ? text : FormatValue(value);
        }

        private static string FormatValue(object value)
        {
            switch (value)
            {
                case null:
                    return "null";
                case UnityEngine.Object unityObject:
                    // A destroyed object is not C# null, but Unity's == operator treats it as null.
                    return unityObject == null ? "null" : FormatUnityObject(unityObject);
                case string text:
                    return Quote(text);
                case bool boolean:
                    return boolean ? "true" : "false";
                case char or Enum:
                    return Quote(value.ToString());
                case IEnumerable enumerable:
                    return FormatEnumerable(enumerable);
            }

            var type = value.GetType();
            if (type.IsPrimitive || value is decimal)
            {
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            }

            return FormatSerializable(value);
        }

        private static string FormatUnityObject(UnityEngine.Object unityObject)
        {
            return "{\"name\":" + Quote(unityObject.name) + ",\"type\":" + Quote(unityObject.GetType().FullName) +
                   ",\"instanceId\":" + unityObject.GetInstanceID().ToString(CultureInfo.InvariantCulture) + "}";
        }

        private static string FormatEnumerable(IEnumerable enumerable)
        {
            var builder = new StringBuilder("[");
            var first = true;
            foreach (var item in enumerable)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                builder.Append(FormatValue(item));
                first = false;
            }

            return builder.Append(']').ToString();
        }

        private static string FormatSerializable(object value)
        {
            string json;
            try
            {
                json = JsonUtility.ToJson(value);
            }
            catch (ArgumentException)
            {
                json = null;
            }

            // JsonUtility returns "{}" for a value that has no field it can serialize (e.g. a Dictionary).
            return string.IsNullOrEmpty(json) || json == "{}" ? Quote(value.ToString()) : json;
        }

        private static string Quote(string text)
        {
            if (text == null)
            {
                return "null";
            }

            var builder = new StringBuilder(text.Length + 2);
            builder.Append('"');
            foreach (var character in text)
            {
                switch (character)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (character < ' ')
                        {
                            builder.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(character);
                        }

                        break;
                }
            }

            return builder.Append('"').ToString();
        }
    }
}
