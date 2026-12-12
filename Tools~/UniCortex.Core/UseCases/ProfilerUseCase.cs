using System.Text.Json;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.UseCases;

/// <summary>
/// Records with the Unity Profiler and summarizes what it recorded.
/// </summary>
public class ProfilerUseCase(IUnityEditorClient client)
{
    /// <summary>
    /// Clears the recorded frames and starts recording through the Profiler window. Returns a message with the
    /// target being recorded.
    /// </summary>
    public async ValueTask<string> StartRecordingAsync(CancellationToken cancellationToken)
    {
        var response = await client.PostAsync<StartProfilerRecordingRequest, StartProfilerRecordingResponse>(
            ApiRoutes.ProfilerRecordingStart, new StartProfilerRecordingRequest(), cancellationToken);
        return "Profiler recording started; frames recorded before were cleared. " +
               $"Target: {DescribeTarget(response.target)}.";
    }

    /// <summary>
    /// Stops recording, then saves the recorded frames to savePath (a .data file, absolute or relative to the
    /// project root) when it is given.
    /// </summary>
    public async ValueTask<string> StopRecordingAsync(string? savePath, CancellationToken cancellationToken)
    {
        var response = await client.PostAsync<StopProfilerRecordingRequest, StopProfilerRecordingResponse>(
            ApiRoutes.ProfilerRecordingStop, new StopProfilerRecordingRequest { savePath = savePath ?? "" },
            cancellationToken);
        return string.IsNullOrEmpty(response.savedPath)
            ? "Profiler recording stopped."
            : $"Profiler recording stopped. Saved the recorded frames to {response.savedPath}";
    }

    /// <summary>
    /// Returns the summary of the main thread of the recorded frames as JSON, listing up to markerCount markers.
    /// </summary>
    public async ValueTask<string> GetSummaryAsync(int markerCount, CancellationToken cancellationToken)
    {
        var response = await client.GetAsync<GetProfilerSummaryRequest, GetProfilerSummaryResponse>(
            ApiRoutes.ProfilerSummary, new GetProfilerSummaryRequest { markerCount = markerCount },
            cancellationToken);
        return JsonSerializer.Serialize(response, JsonOptions.Default);
    }

    private static string DescribeTarget(string target)
    {
        return target switch
        {
            ProfilerTargets.PlayMode => $"{target} (frames are recorded only in Play Mode)",
            ProfilerTargets.EditMode => $"{target} (the Editor itself)",
            ProfilerTargets.Player => $"{target} (a Player connected to the Profiler)",
            _ => target
        };
    }
}
