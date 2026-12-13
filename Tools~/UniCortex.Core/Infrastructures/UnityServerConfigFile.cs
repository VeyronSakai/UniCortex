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
        using var stream = OpenRead(path);
        return JsonSerializer.Deserialize<UnityServerConfig>(stream, s_jsonOptions);
    }

    /// <summary>
    /// Opens the file so that the Editor can still replace it: on Windows, replacing a file fails while another
    /// process has it open without FileShare.Delete, and the Editor's server then does not start. Clients read the
    /// file for every attempt of a request, also while the Editor writes a new token for a domain reload.
    /// </summary>
    internal static FileStream OpenRead(string path)
    {
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    }
}
