namespace UniCortex.Core.Domains.Models;

/// <summary>
/// The result of compiling code for /csharp/execute: the assembly, or the compile errors.
/// </summary>
/// <param name="Assembly">The compiled assembly. Null when the code did not compile.</param>
/// <param name="Errors">The compile errors, e.g. "(2,1): error CS0103: …". Empty when the code compiled.</param>
public sealed record CSharpScriptCompilation(byte[]? Assembly, IReadOnlyList<string> Errors);
