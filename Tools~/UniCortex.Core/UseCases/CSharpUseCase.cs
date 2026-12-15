using System.Text;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.Infrastructures;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.UseCases;

public class CSharpUseCase(IUnityEditorClient client)
{
    /// <summary>
    /// Imported in every code, so that ordinary Editor code compiles without using directives. The aliases keep
    /// Object and Random from being ambiguous between System and UnityEngine.
    /// </summary>
    public static readonly IReadOnlyList<string> ImplicitUsings =
    [
        "System",
        "System.Collections.Generic",
        "System.Linq",
        "UnityEngine",
        "UnityEngine.SceneManagement",
        "UnityEditor",
        "UnityEditor.SceneManagement",
        "Object = UnityEngine.Object",
        "Random = UnityEngine.Random"
    ];

    private const string NoResultMessage = "The code ran and returned nothing.";

    /// <summary>
    /// Compiles the code against the assemblies loaded in the Editor and runs it on the Editor's main thread.
    /// Returns the string that the code returned, followed by the logs it emitted. Throws with the compile errors, or
    /// with the exception that the code threw and the logs emitted before it.
    /// </summary>
    public async ValueTask<string> ExecuteAsync(string code, CancellationToken cancellationToken)
    {
        var references = await client.GetAsync<object, GetCSharpReferencesResponse>(ApiRoutes.CSharpReferences,
            cancellationToken: cancellationToken);
        var compilation = CSharpScriptCompiler.Compile(code, references.assemblyPaths ?? [], ImplicitUsings);
        if (compilation.Errors.Count > 0)
        {
            throw new InvalidOperationException(
                "The code did not compile:\n" + string.Join("\n", compilation.Errors));
        }

        var request = new ExecuteCSharpRequest
        {
            assembly = Convert.ToBase64String(compilation.Assembly!)
        };
        var response = await client.PostAsync<ExecuteCSharpRequest, ExecuteCSharpResponse>(ApiRoutes.CSharpExecute,
            request, cancellationToken);
        if (!string.IsNullOrEmpty(response.exception))
        {
            throw new InvalidOperationException(FormatException(response));
        }

        return FormatResult(response);
    }

    /// <summary>
    /// Writes the returned string as it is, so that the code decides the format, and the logs after it.
    /// JsonUtility writes a null string as "", so returning null, returning "" and returning nothing look the same.
    /// </summary>
    internal static string FormatResult(ExecuteCSharpResponse response)
    {
        var logs = response.logs ?? [];
        if (logs.Count == 0)
        {
            return string.IsNullOrEmpty(response.result) ? NoResultMessage : response.result;
        }

        var builder = new StringBuilder();
        if (!string.IsNullOrEmpty(response.result))
        {
            builder.Append(response.result).Append("\n\n");
        }

        builder.Append("Logs").Append(DescribeOmittedLogs(response)).Append(':');
        AppendLogs(builder, logs);
        return builder.ToString();
    }

    internal static string FormatException(ExecuteCSharpResponse response)
    {
        var logs = response.logs ?? [];
        var builder = new StringBuilder("The code threw an exception:\n").Append(response.exception);
        if (logs.Count > 0)
        {
            builder.Append("\n\nLogs before the exception").Append(DescribeOmittedLogs(response)).Append(':');
            AppendLogs(builder, logs);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Says that only the last logs are listed, when the Editor left the earlier ones out; empty otherwise.
    /// </summary>
    private static string DescribeOmittedLogs(ExecuteCSharpResponse response)
    {
        if (response.omittedLogCount <= 0)
        {
            return "";
        }

        var listed = response.logs.Count;
        return $" (the last {listed} of {listed + response.omittedLogCount}; the Console has the earlier ones: " +
               "get_console_logs, CLI: console logs)";
    }

    private static void AppendLogs(StringBuilder builder, List<CSharpLogEntry> logs)
    {
        foreach (var log in logs)
        {
            builder.Append($"\n[{log.type}] {log.message}");
        }
    }
}
