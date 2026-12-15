using System.Text.Json;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.UseCases;

public class ConsoleUseCase(IUnityEditorClient client)
{
    /// <summary>
    /// Stack traces are empty unless they were asked for, so they are left out then.
    /// </summary>
    private static readonly JsonSerializerOptions s_logsJsonOptions =
        JsonOptions.CreateOmittingEmpty<ConsoleLogEntry>(nameof(ConsoleLogEntry.stackTrace));

    public async ValueTask<string> GetLogsAsync(int? count = null, bool? stackTrace = null,
        bool? log = null, bool? warning = null, bool? error = null,
        CancellationToken cancellationToken = default)
    {
        var request = new GetConsoleLogsRequest
        {
            count = count,
            stackTrace = stackTrace,
            log = log,
            warning = warning,
            error = error
        };
        var response = await client.GetAsync<GetConsoleLogsRequest, GetConsoleLogsResponse>(
            ApiRoutes.ConsoleLogs, request, cancellationToken);
        return JsonSerializer.Serialize(response, s_logsJsonOptions);
    }

    public async ValueTask<string> ClearAsync(CancellationToken cancellationToken)
    {
        await client.PostAsync<ClearConsoleRequest, ClearConsoleResponse>(ApiRoutes.ConsoleClear,
            cancellationToken: cancellationToken);
        return "Console logs cleared successfully.";
    }
}
