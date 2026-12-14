using System.Text.Json;

namespace UniCortex.Core.Domains;

public static class JsonOptions
{
    /// <summary>
    /// Includes fields, since the DTOs shared with the Unity package use public fields for JsonUtility, and leaves
    /// null values out.
    /// </summary>
    public static readonly JsonSerializerOptions Default = new()
    {
        IncludeFields = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };
}
