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
    /// <param name="savePath">.data file inside the project folder to save the recorded frames to, absolute or relative to the project root.</param>
    [Command("stop")]
    public async Task Stop(string savePath = "", CancellationToken cancellationToken = default)
    {
        var message = await profilerUseCase.StopRecordingAsync(savePath, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Summarize one thread of the recorded frames as JSON.</summary>
    /// <param name="markerCount">Number of markers with the most self time to list.</param>
    /// <param name="threadName">Thread to summarize, prefixed with its group and a dot when it has one (e.g. "Job.Worker 0"). Default "Main Thread".</param>
    /// <param name="counters">Counters to summarize, read from the main thread (e.g. "Batches Count,GPU Frame Time").</param>
    /// <param name="callStackCount">Number of recorded call stacks to list, most often first. 0 lists none.</param>
    [Command("summary")]
    public async Task Summary(int markerCount = 10, string? threadName = null, string[]? counters = null,
        int callStackCount = 10, CancellationToken cancellationToken = default)
    {
        var json = await profilerUseCase.GetSummaryAsync(markerCount, threadName, counters, callStackCount,
            cancellationToken);
        Console.WriteLine(json);
    }
}

/// <summary>
/// CLI commands that read and change what the Unity Profiler records.
/// </summary>
public class ProfilerSettingsCommands(ProfilerUseCase profilerUseCase)
{
    /// <summary>Get what the Profiler records as JSON: recording state, target, Deep Profile, Call Stacks and the modules of the Profiler window.</summary>
    [Command("get")]
    public async Task Get(CancellationToken cancellationToken = default)
    {
        var json = await profilerUseCase.GetSettingsAsync(cancellationToken);
        Console.WriteLine(json);
    }

    /// <summary>Change what the Profiler records; only the options given are changed. Changing Deep Profile reloads scripts and is refused in Play Mode.</summary>
    /// <param name="enableDeepProfile">Turn Deep Profile on. Cannot be combined with --disable-deep-profile.</param>
    /// <param name="disableDeepProfile">Turn Deep Profile off. Cannot be combined with --enable-deep-profile.</param>
    /// <param name="callStacks">Kinds of samples to record call stacks for, replacing the current ones: GCAlloc, UnsafeUtilityMalloc, JobHandleComplete, NativeAlloc.</param>
    /// <param name="noCallStacks">Turn Call Stacks off. Cannot be combined with --call-stacks.</param>
    /// <param name="activateModules">Modules of the Profiler window to activate, by the names "profiler settings get" lists.</param>
    /// <param name="deactivateModules">Modules of the Profiler window to deactivate, by the names "profiler settings get" lists.</param>
    [Command("set")]
    public async Task Set(bool enableDeepProfile = false, bool disableDeepProfile = false,
        string[]? callStacks = null, bool noCallStacks = false, string[]? activateModules = null,
        string[]? deactivateModules = null, CancellationToken cancellationToken = default)
    {
        if (enableDeepProfile && disableDeepProfile)
        {
            throw new ArgumentException("--enable-deep-profile and --disable-deep-profile cannot be used together.");
        }

        if (callStacks != null && noCallStacks)
        {
            throw new ArgumentException("--call-stacks and --no-call-stacks cannot be used together.");
        }

        // Neither flag leaves the setting unchanged.
        bool? deepProfiling = enableDeepProfile ? true : disableDeepProfile ? false : null;
        var kinds = noCallStacks ? Array.Empty<string>() : callStacks;
        var message = await profilerUseCase.SetSettingsAsync(deepProfiling, kinds, activateModules,
            deactivateModules, cancellationToken);
        Console.WriteLine(message);
    }
}
