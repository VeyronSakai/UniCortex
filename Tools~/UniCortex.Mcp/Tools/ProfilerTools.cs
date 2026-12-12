using System.ComponentModel;
using JetBrains.Annotations;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.UseCases;

namespace UniCortex.Mcp.Tools;

/// <summary>
/// MCP tools that record with the Unity Profiler and summarize what it recorded.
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
     Description("Summarize the main thread of the frames the Profiler keeps: CPU frame time (average, p95, max " +
                 "and the slowest frame), GC Alloc per frame, and the markers with the most self time. " +
                 "EditorLoop is Editor work outside the game."),
     UsedImplicitly]
    public ValueTask<CallToolResult> GetProfilerSummaryAsync(
        [Description("Number of markers to list. Default 10.")]
        int markerCount = 10,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => profilerUseCase.GetSummaryAsync(markerCount, ct), cancellationToken);
}
