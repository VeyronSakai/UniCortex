using ConsoleAppFramework;
using UniCortex.Core.UseCases;

namespace UniCortex.Cli.Commands;

/// <summary>
/// CLI commands that record with the Unity Profiler and summarize what it recorded.
/// </summary>
public class ProfilerCommands(ProfilerUseCase profilerUseCase)
{
    /// <summary>Start recording with the Profiler through the Profiler window, clearing the frames recorded before.</summary>
    [Command("start")]
    public async Task Start(CancellationToken cancellationToken = default)
    {
        var message = await profilerUseCase.StartRecordingAsync(cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Stop recording with the Profiler.</summary>
    /// <param name="savePath">.data file to save the recorded frames to, absolute or relative to the project root.</param>
    [Command("stop")]
    public async Task Stop(string savePath = "", CancellationToken cancellationToken = default)
    {
        var message = await profilerUseCase.StopRecordingAsync(savePath, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Summarize the main thread of the recorded frames as JSON.</summary>
    /// <param name="markerCount">Number of markers with the most self time to list.</param>
    [Command("summary")]
    public async Task Summary(int markerCount = 10, CancellationToken cancellationToken = default)
    {
        var json = await profilerUseCase.GetSummaryAsync(markerCount, cancellationToken);
        Console.WriteLine(json);
    }
}
