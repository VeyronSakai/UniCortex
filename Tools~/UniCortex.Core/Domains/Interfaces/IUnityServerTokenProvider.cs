namespace UniCortex.Core.Domains.Interfaces;

public interface IUnityServerTokenProvider
{
    /// <summary>
    /// The token that requests to the Editor's server send in the X-UniCortex-Token header, or null when it is not
    /// known (the server then answers 401).
    /// </summary>
    string? GetToken();
}
