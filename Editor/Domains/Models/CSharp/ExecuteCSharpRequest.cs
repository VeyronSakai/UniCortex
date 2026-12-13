using System;

namespace UniCortex.Editor.Domains.Models
{
    [Serializable]
    public class ExecuteCSharpRequest
    {
        /// <summary>
        /// The compiled assembly, Base64-encoded. It must define the method named in CSharpScriptEntryPoint.
        /// </summary>
        public string assembly;
    }
}
