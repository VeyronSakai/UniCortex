using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Infrastructures;

public sealed class UnityServerConfigProvider : IUnityServerConfigProvider
{
    /// <inheritdoc />
    public UnityServerConfig? GetConfig()
    {
        return GetConfig(Environment.GetEnvironmentVariable("UNICORTEX_PROJECT_PATH"));
    }

    /// <summary>
    /// The contents of Library/UniCortex/config.json of the project; null when the project path is not set or the
    /// file does not exist.
    /// </summary>
    internal static UnityServerConfig? GetConfig(string? projectPath)
    {
        if (string.IsNullOrEmpty(projectPath))
        {
            return null;
        }

        var path = UnityServerConfigFile.GetPath(projectPath);
        return File.Exists(path) ? UnityServerConfigFile.Read(path) : null;
    }
}
