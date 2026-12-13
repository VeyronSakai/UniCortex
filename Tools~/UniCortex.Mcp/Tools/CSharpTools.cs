using System.ComponentModel;
using JetBrains.Annotations;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.UseCases;

namespace UniCortex.Mcp.Tools;

[McpServerToolType, UsedImplicitly]
public class CSharpTools(CSharpUseCase csharpUseCase, IAsyncOperationSequencer sequencer)
{
    [McpServerTool(Name = "execute_csharp", ReadOnly = false, Destructive = true),
     Description("Run C# statements on the Unity Editor's main thread (Edit or Play Mode) and return the string " +
                 "that the code returns and the logs, or the compile errors or the exception. Use it only for what " +
                 "no other tool covers: the dedicated tools edit prefabs, serialized properties and Timeline through " +
                 "SerializedObject and Undo, which record prefab overrides and dirty state correctly. One Undo " +
                 "reverts what the code recorded with the Undo API. Running code cannot be stopped, so avoid " +
                 "endless loops."),
     UsedImplicitly]
    public ValueTask<CallToolResult> ExecuteCSharpAsync(
        [Description("C# statements, run as a method body. May start with using directives and `return` a " +
                     "string; format any other value yourself, e.g. with string.Join or " +
                     "$\"{go.name} {go.GetInstanceID()}\". System, System.Linq, System.Collections.Generic, " +
                     "UnityEngine, UnityEditor and their SceneManagement namespaces are imported.")]
        string code,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => csharpUseCase.ExecuteAsync(code, ct), cancellationToken);
}
