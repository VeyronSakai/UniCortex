using System.Net;
using System.Net.Http;
using System.Text.Json;
using NUnit.Framework;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.UseCases;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.UseCases;

[TestFixture]
public class TestUseCaseUnitTest
{
    private static readonly JsonSerializerOptions s_jsonOptions = new() { IncludeFields = true };

    [Test]
    public async ValueTask RunAsync_StartsRunThenReturnsStoredResult()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        var useCase = new TestUseCase(client);

        // Act
        var json = await useCase.RunAsync(cancellationToken: CancellationToken.None);

        // Assert
        var response = JsonSerializer.Deserialize<RunTestsResponse>(json, s_jsonOptions)!;
        Assert.That(response.passed, Is.EqualTo(1));
        Assert.That(response.results.Select(r => r.name), Is.EqualTo(new[] { "StoredTest", "FailedTest" }));
        Assert.That(client.PostCallCount, Is.EqualTo(1));
        Assert.That(client.GetCallCount, Is.EqualTo(1));
    }

    [Test]
    public async ValueTask RunAsync_WithIncludePassedFalse_LeavesOutPassedResultsAndKeepsCounts()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        var useCase = new TestUseCase(client);

        // Act
        var json = await useCase.RunAsync(includePassed: false, cancellationToken: CancellationToken.None);

        // Assert
        var response = JsonSerializer.Deserialize<RunTestsResponse>(json, s_jsonOptions)!;
        Assert.That(response.passed, Is.EqualTo(1));
        Assert.That(response.failed, Is.EqualTo(1));
        Assert.That(response.results.Select(r => r.name), Is.EqualTo(new[] { "FailedTest" }));
    }

    [Test]
    public async ValueTask RunAsync_LeavesOutEmptyMessages()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        var useCase = new TestUseCase(client);

        // Act
        var json = await useCase.RunAsync(cancellationToken: CancellationToken.None);

        // Assert
        // The passed test has no message, and the failed one keeps its own.
        Assert.That(json, Does.Contain("""{"name":"StoredTest","status":"Passed","duration":0.1}"""));
        Assert.That(json, Does.Contain("""{"name":"FailedTest","status":"Failed","duration":0.2,"message":"Expected 1 but was 2."}"""));
    }

    [Test]
    public void RunAsync_RethrowsWithoutPolling_WhenServerRejectsRunRequest()
    {
        // Arrange
        var client = new FakeUnityEditorClient
        {
            PostException = new HttpRequestException("Cannot run tests in Play Mode.", null,
                HttpStatusCode.BadRequest)
        };
        var useCase = new TestUseCase(client);

        // Act
        var ex = Assert.ThrowsAsync<HttpRequestException>(async () =>
            await useCase.RunAsync(cancellationToken: CancellationToken.None));

        // Assert
        Assert.That(ex!.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(client.GetCallCount, Is.EqualTo(0));
    }

    private sealed class FakeUnityEditorClient : IUnityEditorClient
    {
        public Exception? PostException { get; init; }
        public int PostCallCount { get; private set; }
        public int GetCallCount { get; private set; }

        public ValueTask WaitForServerAsync(CancellationToken cancellationToken = default)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask<TRes> PostAsync<TReq, TRes>(string route, TReq? request = null,
            CancellationToken cancellationToken = default) where TReq : class
        {
            PostCallCount++;
            if (PostException != null)
            {
                throw PostException;
            }

            if (typeof(TRes) == typeof(RunTestsAcceptedResponse))
            {
                object accepted = new RunTestsAcceptedResponse(true);
                return new ValueTask<TRes>((TRes)accepted);
            }

            throw new InvalidOperationException("Unexpected PostAsync call.");
        }

        public ValueTask<TRes> GetAsync<TReq, TRes>(string route, TReq? request = null,
            CancellationToken cancellationToken = default) where TReq : class
        {
            if (typeof(TRes) == typeof(RunTestsResponse))
            {
                GetCallCount++;
                object response = new RunTestsResponse(1, 1, 0, new List<TestResultEntry>
                {
                    new("StoredTest", "Passed", 0.1f), new("FailedTest", "Failed", 0.2f, "Expected 1 but was 2.")
                });
                return new ValueTask<TRes>((TRes)response);
            }

            throw new InvalidOperationException("Unexpected GetAsync call.");
        }
    }
}
