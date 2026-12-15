namespace UniCortex.Core.Domains.Interfaces;

public interface IUnityServerUrlProvider
{
    /// <summary>
    /// Returns the serverUrl in Library/UniCortex/config.json of the project at UNICORTEX_PROJECT_PATH. Throws
    /// <see cref="InvalidOperationException"/> when the variable is not set, the file is missing, or the URL is not
    /// an http URL of 127.0.0.1.
    /// </summary>
    string GetUrl();
}
