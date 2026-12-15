using System.Collections.Generic;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface ICSharpScriptOperations
    {
        /// <summary>
        /// Lists the files of the assemblies loaded in the Editor, one per assembly name. Called from a thread of
        /// the HTTP server rather than the main thread, so it must not call Unity APIs.
        /// </summary>
        List<string> GetReferencePaths();

        /// <summary>
        /// Loads a compiled assembly and runs its entry point (see CSharpScriptEntryPoint).
        /// </summary>
        ExecuteCSharpResponse Execute(byte[] assembly);
    }
}
