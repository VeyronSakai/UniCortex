using System.ComponentModel;
using JetBrains.Annotations;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.UseCases;

namespace UniCortex.Mcp.Tools;

/// <summary>
/// MCP tools that record with the Unity Profiler, summarize what it recorded and change what it records.
/// </summary>
[McpServerToolType, UsedImplicitly]
public class ProfilerTools(ProfilerUseCase profilerUseCase, IAsyncOperationSequencer sequencer)
{
    /// <summary>
    /// Starts recording with the Profiler (start_profiler_recording).
    /// </summary>
    [McpServerTool(Name = "start_profiler_recording", ReadOnly = false),
     Description("Start recording with the Unity Profiler through the Profiler window (opened if closed), " +
                 "clearing the frames recorded before. Keeps the target selected in the window; " +
                 "with PlayMode, frames are recorded only in Play Mode. The Profiler keeps the last 300 frames " +
                 "by default."),
     UsedImplicitly]
    public ValueTask<CallToolResult> StartProfilerRecordingAsync(CancellationToken cancellationToken)
        => McpToolExecution.ExecuteTextAsync(sequencer, profilerUseCase.StartRecordingAsync, cancellationToken);

    /// <summary>
    /// Stops recording with the Profiler, optionally saving the frames (stop_profiler_recording).
    /// </summary>
    [McpServerTool(Name = "stop_profiler_recording", ReadOnly = false),
     Description("Stop recording with the Unity Profiler, optionally saving the recorded frames to a .data file " +
                 "that the Profiler window can load."),
     UsedImplicitly]
    public ValueTask<CallToolResult> StopProfilerRecordingAsync(
        [Description(".data file to save the recorded frames to, absolute or relative to the project root. " +
                     "Omit to not save.")]
        string? savePath = null,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => profilerUseCase.StopRecordingAsync(savePath, ct), cancellationToken);

    /// <summary>
    /// Summarizes the recorded frames (get_profiler_summary).
    /// </summary>
    [McpServerTool(Name = "get_profiler_summary", ReadOnly = true),
     Description("Summarize one thread of the frames the Profiler keeps: CPU time of the whole frame (average, " +
                 "p95, max and the slowest frame), the thread's GC Alloc per frame and markers with the most self " +
                 "time, the counters asked for, and the call stacks recorded with Call Stacks " +
                 "(see set_profiler_settings). EditorLoop is Editor work outside the game."),
     UsedImplicitly]
    public ValueTask<CallToolResult> GetProfilerSummaryAsync(
        [Description("Number of markers to list. Default 10.")]
        int markerCount = 10,
        [Description("Thread to summarize, prefixed with its group and a dot when it has one " +
                     "(e.g. \"Render Thread\", \"Job.Worker 0\"); threads with the same name are added up. " +
                     "Default \"Main Thread\". An unknown name returns the recorded threads.")]
        string? threadName = null,
        [Description("Counters to summarize (average, max and last value), read from the main thread " +
                     "(e.g. \"Batches Count\", \"SetPass Calls Count\", \"GPU Frame Time\", " +
                     "\"Total Used Memory\"). An unknown name returns the recorded counters.")]
        string[]? counters = null,
        [Description("Number of recorded call stacks to list, most often first. Default 10; 0 lists none.")]
        int callStackCount = 10,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => profilerUseCase.GetSummaryAsync(markerCount, threadName, counters, callStackCount, ct),
            cancellationToken);

    /// <summary>
    /// Gets what the Profiler records (get_profiler_settings).
    /// </summary>
    [McpServerTool(Name = "get_profiler_settings", ReadOnly = true),
     Description("Get what the Unity Profiler records: whether it is recording, the target (PlayMode, EditMode " +
                 "or Player), Deep Profile, the kinds of samples recorded with call stacks (Call Stacks), and " +
                 "the modules of the Profiler window with whether each is active. Opens the Profiler window if " +
                 "it is closed."),
     UsedImplicitly]
    public ValueTask<CallToolResult> GetProfilerSettingsAsync(CancellationToken cancellationToken)
        => McpToolExecution.ExecuteTextAsync(sequencer, profilerUseCase.GetSettingsAsync, cancellationToken);

    /// <summary>
    /// Changes what the Profiler records (set_profiler_settings).
    /// </summary>
    [McpServerTool(Name = "set_profiler_settings", ReadOnly = false),
     Description("Change what the Unity Profiler records, for the frames recorded afterwards. Only the " +
                 "arguments given are changed. Changing Deep Profile of the Editor reloads scripts (waits for " +
                 "it) and is refused in Play Mode. Returns the settings after the change."),
     UsedImplicitly]
    public ValueTask<CallToolResult> SetProfilerSettingsAsync(
        [Description("Turn Deep Profile on or off. On, every C# method call is recorded as a marker, which " +
                     "slows the Editor and makes times longer.")]
        bool? deepProfiling = null,
        [Description("Kinds of samples to record call stacks for, replacing the current ones: GCAlloc, " +
                     "UnsafeUtilityMalloc, JobHandleComplete, NativeAlloc. An empty array turns Call Stacks off.")]
        string[]? callStacks = null,
        [Description("Modules of the Profiler window to activate, by the names get_profiler_settings lists " +
                     "(e.g. \"GPU Usage\").")]
        string[]? activateModules = null,
        [Description("Modules of the Profiler window to deactivate, by the names get_profiler_settings lists.")]
        string[]? deactivateModules = null,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => profilerUseCase.SetSettingsAsync(deepProfiling, callStacks, activateModules, deactivateModules,
                ct),
            cancellationToken);
}
