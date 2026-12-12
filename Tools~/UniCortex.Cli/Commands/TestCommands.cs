using ConsoleAppFramework;
using UniCortex.Core.UseCases;

namespace UniCortex.Cli.Commands;

public class TestCommands(TestUseCase testUseCase)
{
    /// <summary>Run Unity Test Runner tests and wait for completion. Fails while a loaded scene or the Prefab in Prefab Mode has unsaved changes.</summary>
    /// <param name="testMode">Test mode: "EditMode" or "PlayMode".</param>
    /// <param name="testNames">Specific test names to run.</param>
    /// <param name="groupNames">Test group names to run.</param>
    /// <param name="categoryNames">Test category names to run.</param>
    /// <param name="assemblyNames">Test assembly names to run.</param>
    /// <param name="noPassed">Leave out the results of passed tests; the passed count is kept.</param>
    [Command("run")]
    public async Task Run(string? testMode = null, string[]? testNames = null,
        string[]? groupNames = null, string[]? categoryNames = null,
        string[]? assemblyNames = null, bool noPassed = false, CancellationToken cancellationToken = default)
    {
        var json = await testUseCase.RunAsync(testMode, testNames, groupNames, categoryNames,
            assemblyNames, noPassed ? false : null, cancellationToken);
        Console.WriteLine(json);
    }
}
