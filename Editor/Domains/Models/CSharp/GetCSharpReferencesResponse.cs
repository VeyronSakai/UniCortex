using System;
using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class GetCSharpReferencesResponse
    {
        /// <summary>
        /// Paths of the assembly files loaded in the Editor, one per assembly name, to compile code against.
        /// </summary>
        public List<string> assemblyPaths;

        public GetCSharpReferencesResponse(List<string> assemblyPaths)
        {
            this.assemblyPaths = assemblyPaths;
        }
    }
}
