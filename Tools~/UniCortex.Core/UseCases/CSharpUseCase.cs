using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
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

    /// <summary>
    /// Writes null values, so that a code returning null shows "result": null, and leaves quotes and non-ASCII
    /// characters unescaped, so that names stay readable.
    /// </summary>
    private static readonly JsonSerializerOptions s_resultJsonOptions = new()
    {
        IncludeFields = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Compiles the code against the assemblies loaded in the Editor and runs it on the Editor's main thread.
    /// Returns the returned value and the logs as JSON. Throws with the compile errors, or with the exception that
    /// the code threw and the logs emitted before it.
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
        var logs = response.logs ?? [];
        if (!string.IsNullOrEmpty(response.exception))
        {
            throw new InvalidOperationException(FormatException(response.exception, logs));
        }

        // JsonUtility writes null strings as "", so an empty type means that the code returned null.
        var returnedNull = string.IsNullOrEmpty(response.resultType);
        return JsonSerializer.Serialize(new
        {
            result = returnedNull ? null : ParseResult(response.result, response.resultType),
            resultType = returnedNull ? null : response.resultType,
            logs
        }, s_resultJsonOptions);
    }

    /// <summary>
    /// The Editor sends a returned string as it is and any other value as JSON, which is embedded as JSON rather than
    /// as a string full of escaped quotes.
    /// </summary>
    private static object? ParseResult(string result, string resultType)
    {
        if (resultType == typeof(string).FullName)
        {
            return result;
        }

        try
        {
            return JsonNode.Parse(result);
        }
        catch (JsonException)
        {
            // e.g. a float that is NaN, which JSON cannot represent.
            return result;
        }
    }

    private static string FormatException(string exception, List<CSharpLogEntry> logs)
    {
        var builder = new StringBuilder("The code threw an exception:\n").Append(exception);
        if (logs.Count > 0)
        {
            builder.Append("\n\nLogs before the exception:");
            foreach (var log in logs)
            {
                builder.Append($"\n[{log.type}] {log.message}");
            }
        }

        return builder.ToString();
    }
}
