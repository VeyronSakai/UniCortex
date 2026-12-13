using ConsoleAppFramework;
using UniCortex.Core.UseCases;

namespace UniCortex.Cli.Commands;

public class CSharpCommands(CSharpUseCase csharpUseCase)
{
    /// <summary>Run C# statements on the Unity Editor's main thread and print the returned value and logs.</summary>
    /// <param name="code">C# statements run as a method body. May start with usings and `return` a value.</param>
    [Command("execute")]
    public async Task Execute([Argument] string code, CancellationToken cancellationToken = default)
    {
        var result = await csharpUseCase.ExecuteAsync(code, cancellationToken);
        Console.WriteLine(result);
    }
}
