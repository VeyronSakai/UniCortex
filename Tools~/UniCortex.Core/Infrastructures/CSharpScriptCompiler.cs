using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using UniCortex.Core.Domains.Models;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Compiles code for /csharp/execute with Roslyn, so that the Unity package needs no compiler and writes no files.
/// The code is C# statements, optionally preceded by using directives, which become the body of the entry point
/// (CSharpScriptEntryPoint) that returns the string of their return statement.
/// </summary>
public static class CSharpScriptCompiler
{
    /// <summary>
    /// The file name that compile errors use for the code, with the line numbers of the code.
    /// </summary>
    public const string CodeFileName = "code";

    /// <summary>
    /// The C# version of Unity 2022.3, so that code accepted here also compiles in the user's own scripts.
    /// </summary>
    private static readonly CSharpParseOptions s_parseOptions = new(LanguageVersion.CSharp9);

    private static readonly CSharpCompilationOptions s_compilationOptions = new(
        OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Debug, allowUnsafe: true);

    private static readonly CSharpScriptReferenceCache s_references = new();

    /// <summary>
    /// Compiles the code against the given assembly files.
    /// </summary>
    /// <param name="code">C# statements, optionally preceded by using directives.</param>
    /// <param name="referencePaths">The assembly files to compile against, e.g. those loaded in the Editor.</param>
    /// <param name="implicitUsings">
    /// Using directives added to the code without "using" and ";", e.g. "System" or "Object = UnityEngine.Object".
    /// An alias that the code declares itself replaces the implicit one.
    /// </param>
    public static CSharpScriptCompilation Compile(string code, IReadOnlyList<string> referencePaths,
        IEnumerable<string> implicitUsings)
    {
        var source = BuildSource(code, implicitUsings);
        var tree = CSharpSyntaxTree.ParseText(source, s_parseOptions, encoding: Encoding.UTF8);
        var references = s_references.Get(referencePaths);

        // A new name each time. Mono cannot replace or unload a loaded assembly: an assembly with a fixed name would be
        // loaded next to the earlier ones until the next domain reload, and a lookup by assembly name (e.g.
        // Type.GetType) could not tell them apart.
        var compilation = CSharpCompilation.Create($"UniCortexScript.{Guid.NewGuid():N}", [tree], references,
            s_compilationOptions);

        using var assembly = new MemoryStream();
        var result = compilation.Emit(assembly);
        if (!result.Success)
        {
            var errors = result.Diagnostics
                .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
                .Select(FormatError)
                .ToList();
            return new CSharpScriptCompilation(null, errors);
        }

        return new CSharpScriptCompilation(assembly.ToArray(), []);
    }

    private static string BuildSource(string code, IEnumerable<string> implicitUsings)
    {
        // Using directives may only come before the statements, outside the method that runs them.
        var root = (CompilationUnitSyntax)CSharpSyntaxTree
            .ParseText(code, s_parseOptions.WithKind(SourceCodeKind.Script)).GetRoot();
        var usingsEnd = root.Usings.Count == 0 ? 0 : root.Usings.Last().FullSpan.End;
        var bodyLine = root.SyntaxTree.GetLineSpan(new Microsoft.CodeAnalysis.Text.TextSpan(usingsEnd, 0))
            .StartLinePosition.Line + 1;
        var declaredAliases = root.Usings
            .Where(directive => directive.Alias != null)
            .Select(directive => directive.Alias!.Name.Identifier.ValueText)
            .ToHashSet();

        var implicitUsingLines = string.Join("\n", implicitUsings
            .Where(implicitUsing => !IsAliasDeclaredByCode(implicitUsing, declaredAliases))
            .Select(implicitUsing => $"using {implicitUsing};"));

        // #line maps compile errors back to the lines of the code as it was sent. The code is inserted at the start of
        // a line, so that the columns of its errors match too.
        return $$"""
            {{implicitUsingLines}}
            #line 1 "{{CodeFileName}}"
            {{code[..usingsEnd]}}
            #line default
            public static class {{CSharpScriptEntryPoint.TypeName}}
            {
                public static string {{CSharpScriptEntryPoint.MethodName}}()
                {
            #line {{bodyLine}} "{{CodeFileName}}"
            {{code[usingsEnd..]}}
            #line default
                    // Unreachable when the code returns on every path, which is only a warning.
                    return null;
                }
            }
            """;
    }

    /// <summary>
    /// Whether the implicit using is an alias (e.g. "Object = UnityEngine.Object") that the code declares itself.
    /// </summary>
    private static bool IsAliasDeclaredByCode(string implicitUsing, HashSet<string> declaredAliases)
    {
        return implicitUsing.Split('=', 2) is [var alias, _] && declaredAliases.Contains(alias.Trim());
    }

    private static string FormatError(Diagnostic diagnostic)
    {
        var message = $"error {diagnostic.Id}: {diagnostic.GetMessage(CultureInfo.InvariantCulture)}";
        var span = diagnostic.Location.GetMappedLineSpan();

        // Errors in the generated code around the statements (e.g. after an unbalanced brace) have no line of the code.
        if (!span.IsValid || !span.HasMappedPath || span.Path != CodeFileName)
        {
            return message;
        }

        var start = span.StartLinePosition;
        return $"({start.Line + 1},{start.Character + 1}): {message}";
    }
}
