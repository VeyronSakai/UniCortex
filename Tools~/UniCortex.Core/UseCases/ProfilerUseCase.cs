using System.Text.Json;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.UseCases;

/// <summary>
/// Records with the Unity Profiler, summarizes what it recorded and changes what it records.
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
    /// Returns the summary of one thread of the recorded frames as JSON: up to markerCount markers, the counters
    /// named in counters and up to callStackCount recorded call stacks. threadName defaults to the main thread.
    /// </summary>
    public async ValueTask<string> GetSummaryAsync(int markerCount, string? threadName, string[]? counters,
        int callStackCount, CancellationToken cancellationToken)
    {
        var request = new GetProfilerSummaryRequest
        {
            markerCount = markerCount,
            threadName = string.IsNullOrEmpty(threadName) ? null : threadName,
            counters = counters is { Length: > 0 } ? string.Join(",", counters) : null,
            callStackCount = callStackCount
        };
        var response = await client.GetAsync<GetProfilerSummaryRequest, GetProfilerSummaryResponse>(
            ApiRoutes.ProfilerSummary, request, cancellationToken);
        return JsonSerializer.Serialize(response, JsonOptions.Default);
    }

    /// <summary>
    /// Returns what the Profiler records as JSON.
    /// </summary>
    public async ValueTask<string> GetSettingsAsync(CancellationToken cancellationToken)
    {
        var response = await client.GetAsync<GetProfilerSettingsRequest, GetProfilerSettingsResponse>(
            ApiRoutes.ProfilerSettings, cancellationToken: cancellationToken);
        return JsonSerializer.Serialize(response, JsonOptions.Default);
    }

    /// <summary>
    /// Changes the settings given (null leaves one as it is) and returns a message with the settings after the
    /// change. When Deep Profile of the Editor changes, waits for the scripts to be reloaded.
    /// </summary>
    public async ValueTask<string> SetSettingsAsync(bool? deepProfiling, string[]? callStacks,
        string[]? activateModules, string[]? deactivateModules, CancellationToken cancellationToken)
    {
        var request = new SetProfilerSettingsRequest
        {
            deepProfiling = deepProfiling,
            callStacks = callStacks,
            activateModules = activateModules,
            deactivateModules = deactivateModules
        };
        var response = await client.PostAsync<SetProfilerSettingsRequest, SetProfilerSettingsResponse>(
            ApiRoutes.ProfilerSettings, request, cancellationToken);

        if (response.domainReloading)
        {
            // The response comes right before the domain reload starts. /editor/status is then answered by the
            // server of the new domain, as in EditorUseCase.ReloadDomainAsync.
            await client.GetAsync<GetEditorStatusRequest, GetEditorStatusResponse>(ApiRoutes.Status,
                cancellationToken: cancellationToken);
        }

        var settings = await GetSettingsAsync(cancellationToken);
        var message = response.domainReloading
            ? "Profiler settings changed; scripts were reloaded to apply Deep Profile."
            : "Profiler settings changed.";
        return $"{message} Current settings: {settings}";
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
