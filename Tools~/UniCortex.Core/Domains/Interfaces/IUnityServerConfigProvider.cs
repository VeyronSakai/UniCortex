using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Domains.Interfaces;

public interface IUnityServerConfigProvider
{
    /// <summary>
    /// The address and the token of the Editor's server as Library/UniCortex/config.json holds them now, read
    /// together in one read; null when the file does not exist.
    /// </summary>
    UnityServerConfig? GetConfig();
}
