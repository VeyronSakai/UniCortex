using UniCortex.Core.Domains.Interfaces;

namespace UniCortex.Core.Infrastructures;

public sealed class UnityServerTokenProvider : IUnityServerTokenProvider
{
    /// <inheritdoc />
    public string? GetToken()
    {
        return GetToken(
            Environment.GetEnvironmentVariable("UNICORTEX_TOKEN"),
            Environment.GetEnvironmentVariable("UNICORTEX_PROJECT_PATH"));
    }

    /// <summary>
    /// The token from UNICORTEX_TOKEN if it is set (for clients that set only UNICORTEX_URL), otherwise from
    /// Library/UniCortex/config.json in the project; null when neither has one.
    /// </summary>
    internal static string? GetToken(string? environmentToken, string? projectPath)
    {
        if (!string.IsNullOrEmpty(environmentToken))
        {
            return environmentToken;
        }

        if (string.IsNullOrEmpty(projectPath))
        {
            return null;
        }

        var path = UnityServerConfigFile.GetPath(projectPath);
        return File.Exists(path) ? UnityServerConfigFile.Read(path)?.token : null;
    }
}
