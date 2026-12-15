using System.Threading.Tasks;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface ICompilationPipeline
    {
        /// <summary>
        /// Requests a script compilation. Must be called on the main thread.
        /// The returned task completes with true when the compilation succeeded and the domain is about to be
        /// reloaded, or with false when the compilation failed with errors (the domain is not reloaded).
        /// </summary>
        Task<bool> RequestScriptCompilationAsync();

        /// <summary>
        /// Requests a domain reload without compiling. Must be called on the main thread. The returned task
        /// completes when the domain is about to be reloaded.
        /// </summary>
        Task RequestScriptReloadAsync();
    }
}
