using System.Collections.Generic;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Tests.TestDoubles
{
    internal sealed class SpyCSharpScriptOperations : ICSharpScriptOperations
    {
        public int GetReferencePathsCallCount { get; private set; }
        public int ExecuteCallCount { get; private set; }
        public byte[] LastAssembly { get; private set; }
        public List<string> ReferencePaths { get; set; } = new() { "/path/to/UnityEngine.CoreModule.dll" };

        public ExecuteCSharpResponse ExecuteResponse { get; set; } =
            new("42", "System.Int32", new List<CSharpLogEntry>(), null);

        public List<string> GetReferencePaths()
        {
            GetReferencePathsCallCount++;
            return ReferencePaths;
        }

        public ExecuteCSharpResponse Execute(byte[] assembly)
        {
            ExecuteCallCount++;
            LastAssembly = assembly;
            return ExecuteResponse;
        }
    }
}
