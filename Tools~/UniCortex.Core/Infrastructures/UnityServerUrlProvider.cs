using UniCortex.Core.Domains.Interfaces;

namespace UniCortex.Core.Infrastructures;

public sealed class UnityServerUrlProvider : IUnityServerUrlProvider
{
    public string GetUrl()
    {
        var projectPath = Environment.GetEnvironmentVariable("UNICORTEX_PROJECT_PATH");
        if (projectPath is null)
        {
            throw new InvalidOperationException(
                "UNICORTEX_PROJECT_PATH environment variable is not set. " +
                "Set it to your Unity project path.");
        }

        var path = UnityServerConfigFile.GetPath(projectPath);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException(
                $"UniCortex config file not found: {path}. " +
                "Make sure the Unity project is open and UniCortex is running.");
        }

        var config = UnityServerConfigFile.Read(path);
        if (string.IsNullOrEmpty(config?.serverUrl))
        {
            throw new InvalidOperationException(
                $"serverUrl is missing or empty in {path}. " +
                "Make sure the Unity project is open and UniCortex is running.");
        }

        if (!IsLoopbackHttpUrl(config.serverUrl))
        {
            throw new InvalidOperationException(
                $"serverUrl in {path} is not an http URL of a loopback address: {config.serverUrl}. " +
                "The Editor writes the file when its server starts; open the project in Unity to write it again.");
        }

        return config.serverUrl;
    }

    /// <summary>
    /// Requests carry the session's token and code to run, so they may go only to the Editor on this machine,
    /// whatever a config.json that came with someone else's project says.
    /// </summary>
    internal static bool IsLoopbackHttpUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               uri.Scheme == Uri.UriSchemeHttp &&
               uri.IsLoopback;
    }
}
