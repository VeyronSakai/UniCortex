using System.Text.Json;
using System.Text.Json.Nodes;

namespace UniCortex.Core.Domains;

/// <summary>
/// The JSON Schema of a tool's parameters, as agents read it at the start of a session.
/// </summary>
public static class ToolInputSchema
{
    private const string TypeKey = "type";
    private const string DefaultKey = "default";
    private const string NullType = "null";

    /// <summary>
    /// Returns the schema without null defaults and without "null" in type lists, at every level. An optional
    /// parameter (e.g. int? depth = null) is generated as {"type":["integer","null"],"default":null}, which says no
    /// more than {"type":"integer"} on a parameter that is not required, and agents read every schema as tokens.
    /// </summary>
    public static JsonElement Compact(JsonElement schema)
    {
        var node = JsonSerializer.SerializeToNode(schema);
        CompactNode(node);
        return JsonSerializer.SerializeToElement(node);
    }

    private static void CompactNode(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                CompactObject(obj);
                break;
            case JsonArray array:
                // By index: the enumerator of JsonArray is a class, so foreach would allocate it.
                for (var i = 0; i < array.Count; i++)
                {
                    CompactNode(array[i]);
                }

                break;
        }
    }

    private static void CompactObject(JsonObject obj)
    {
        // A property whose value is JSON null is stored as a null node.
        if (obj.TryGetPropertyValue(DefaultKey, out var defaultValue) && defaultValue is null)
        {
            obj.Remove(DefaultKey);
        }

        if (obj[TypeKey] is JsonArray types)
        {
            RemoveNullType(obj, types);
        }

        // By index: the enumerator of JsonObject is a class, so foreach would allocate it.
        for (var i = 0; i < obj.Count; i++)
        {
            CompactNode(obj.GetAt(i).Value);
        }
    }

    /// <summary>
    /// Removes "null" from the type list of the object, and writes a list left with one type as that type.
    /// A list of "null" only has no other type to keep, so it is left as it is.
    /// </summary>
    private static void RemoveNullType(JsonObject obj, JsonArray types)
    {
        var nonNullCount = 0;
        for (var i = 0; i < types.Count; i++)
        {
            if (!IsNullType(types[i]))
            {
                nonNullCount++;
            }
        }

        if (nonNullCount == 0)
        {
            return;
        }

        // From the end, so that removing an item does not move the ones still to be looked at.
        for (var i = types.Count - 1; i >= 0; i--)
        {
            if (IsNullType(types[i]))
            {
                types.RemoveAt(i);
            }
        }

        if (types.Count == 1)
        {
            obj[TypeKey] = types[0]?.GetValue<string>();
        }
    }

    private static bool IsNullType(JsonNode? type)
    {
        return type is JsonValue value && value.TryGetValue<string>(out var name) && name == NullType;
    }
}
