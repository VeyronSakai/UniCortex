using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace UniCortex.Core.Domains;

public static class JsonOptions
{
    /// <summary>
    /// Includes fields, since the DTOs shared with the Unity package use public fields for JsonUtility, and leaves
    /// null values out. Characters such as ' and non-ASCII letters (e.g. Japanese names and log messages) are written
    /// as they are rather than as \uXXXX: the output is read by agents and in a terminal, not put into HTML, and an
    /// escaped character takes six characters.
    /// </summary>
    public static readonly JsonSerializerOptions Default = new()
    {
        IncludeFields = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Options like <see cref="Default"/> that also leave the named fields of T out while they are empty (a string
    /// or a list). Unity's JsonUtility writes "" and [] where there is nothing, and a field repeated in every entry
    /// of a long list adds up in what the caller reads.
    /// </summary>
    public static JsonSerializerOptions CreateOmittingEmpty<T>(params string[] fieldNames)
    {
        return new JsonSerializerOptions(Default)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver
            {
                Modifiers = { typeInfo => OmitEmpty(typeInfo, typeof(T), fieldNames) }
            }
        };
    }

    /// <summary>
    /// Makes the named fields of the type be written only while they are not empty.
    /// </summary>
    public static void OmitEmpty(JsonTypeInfo typeInfo, Type type, params string[] fieldNames)
    {
        if (typeInfo.Type != type)
        {
            return;
        }

        // By index: Properties is an interface (IList<T>), so foreach would allocate an enumerator.
        var properties = typeInfo.Properties;
        for (var i = 0; i < properties.Count; i++)
        {
            var property = properties[i];
            if (Array.IndexOf(fieldNames, property.Name) >= 0)
            {
                property.ShouldSerialize = (_, value) => !IsEmpty(value);
            }
        }
    }

    private static bool IsEmpty(object? value)
    {
        return value switch
        {
            null => true,
            string text => text.Length == 0,
            System.Collections.ICollection collection => collection.Count == 0,
            _ => false
        };
    }
}
