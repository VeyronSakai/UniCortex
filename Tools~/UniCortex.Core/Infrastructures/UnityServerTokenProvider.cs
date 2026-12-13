using UniCortex.Core.Domains.Interfaces;

namespace UniCortex.Core.Infrastructures;

public sealed class UnityServerTokenProvider : IUnityServerTokenProvider
{
    /// <inheritdoc />
    public string? GetToken()
    {
        return GetToken(Environment.GetEnvironmentVariable("UNICORTEX_PROJECT_PATH"));
    }

    /// <summary>
    /// The token in Library/UniCortex/config.json of the project; null when the file does not exist or has none.
    /// </summary>
    internal static string? GetToken(string? projectPath)
    {
        if (string.IsNullOrEmpty(projectPath))
        {
            return null;
        }

        var path = UnityServerConfigFile.GetPath(projectPath);
        return File.Exists(path) ? UnityServerConfigFile.Read(path)?.token : null;
    }
}
