using System.Text.Json;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.UseCases;

public class TestUseCase(IUnityEditorClient client)
{
    /// <summary>
    /// Passed tests have no message, so it is left out of their entries.
    /// </summary>
    private static readonly JsonSerializerOptions s_resultJsonOptions =
        JsonOptions.CreateOmittingEmpty<TestResultEntry>(nameof(TestResultEntry.message));

    /// <summary>
    /// Runs Unity Test Runner tests, waits for the result and returns it. With includePassed false, the entries of
    /// passed tests are left out, while the passed, failed and skipped counts stay.
    /// </summary>
    public async ValueTask<string> RunAsync(string? testMode = null, string[]? testNames = null,
        string[]? groupNames = null, string[]? categoryNames = null, string[]? assemblyNames = null,
        bool? includePassed = null, CancellationToken cancellationToken = default)
    {
        var request = new RunTestsRequest(
            testMode ?? TestModes.EditMode,
            testNames != null ? new List<string>(testNames) : null,
            groupNames != null ? new List<string>(groupNames) : null,
            categoryNames != null ? new List<string>(categoryNames) : null,
            assemblyNames != null ? new List<string>(assemblyNames) : null);

        // POST /tests/run only starts the run. Its result is stored and read with GET /tests/result.
        await client.PostAsync<RunTestsRequest, RunTestsAcceptedResponse>(ApiRoutes.TestsRun, request,
            cancellationToken);

        // GET /tests/result answers with an empty body while the run is in progress; the client retries it
        // (also across domain reloads) until the result is stored.
        var response = await client.GetAsync<GetTestResultRequest, RunTestsResponse>(ApiRoutes.TestsResult,
            cancellationToken: cancellationToken);

        // Filtered here rather than in the Editor: the Editor stores the result as JSON (it has to survive domain
        // reloads during the run), and only what the caller reads needs to be small.
        if (includePassed == false)
        {
            response.results = response.results.Where(r => r.status != TestStatuses.Passed).ToList();
        }

        return JsonSerializer.Serialize(response, s_resultJsonOptions);
    }
}
