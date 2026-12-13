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

        return config.serverUrl;
    }
}
