using System.Text.Json;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Reads Library/UniCortex/config.json (UnityServerConfig), which the Editor writes when its server starts.
/// </summary>
internal static class UnityServerConfigFile
{
    private static readonly JsonSerializerOptions s_jsonOptions = new() { IncludeFields = true };

    /// <summary>
    /// The path of the file in the Unity project at the path.
    /// </summary>
    public static string GetPath(string projectPath)
    {
        return Path.Combine(projectPath, "Library", "UniCortex", "config.json");
    }

    /// <summary>
    /// Reads the file at the path.
    /// </summary>
    public static UnityServerConfig? Read(string path)
    {
        return JsonSerializer.Deserialize<UnityServerConfig>(File.ReadAllText(path), s_jsonOptions);
    }
}
