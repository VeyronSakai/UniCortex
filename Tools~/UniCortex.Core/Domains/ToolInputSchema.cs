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
            var nonNullTypes = types
                .Select(type => type?.GetValue<string>())
                .Where(type => type != NullType)
                .ToList();

            // A list of "null" only has no other type to keep, so it is left as it is.
            if (nonNullTypes.Count == 1)
            {
                obj[TypeKey] = nonNullTypes[0];
            }
            else if (nonNullTypes.Count > 1 && nonNullTypes.Count < types.Count)
            {
                obj[TypeKey] = new JsonArray(nonNullTypes.Select(type => (JsonNode?)JsonValue.Create(type)).ToArray());
            }
        }

        foreach (var property in obj.ToList())
        {
            CompactNode(property.Value);
        }
    }
}
