using NUnit.Framework;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.UseCases;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.UseCases;

[TestFixture]
public class ProfilerUseCaseUnitTest
{
    [Test]
    public async ValueTask SetSettingsAsync_WhenScriptsAreReloaded_WaitsForStatusBeforeReadingSettings()
    {
        // Arrange
        var client = new FakeUnityEditorClient { DomainReloading = true };
        var useCase = new ProfilerUseCase(client);

        // Act
        var message = await useCase.SetSettingsAsync(true, null, null, null, CancellationToken.None);

        // Assert
        Assert.That(message, Does.Contain("scripts were reloaded"));
        Assert.That(client.Calls,
            Is.EqualTo(new[] { ApiRoutes.ProfilerSettings, ApiRoutes.Status, ApiRoutes.ProfilerSettings }));
        Assert.That(client.LastSetRequest?.deepProfiling, Is.True);
    }

    [Test]
    public async ValueTask SetSettingsAsync_WithoutReload_ReadsSettingsAtOnce()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        var useCase = new ProfilerUseCase(client);

        // Act
        var message = await useCase.SetSettingsAsync(null, [], ["Rendering"], null, CancellationToken.None);

        // Assert
        Assert.That(message, Does.StartWith("Profiler settings changed. Current settings: {"));
        Assert.That(client.Calls, Is.EqualTo(new[] { ApiRoutes.ProfilerSettings, ApiRoutes.ProfilerSettings }));
        Assert.That(client.LastSetRequest?.callStacks, Is.Empty);
        Assert.That(client.LastSetRequest?.activateModules, Is.EqualTo(new[] { "Rendering" }));
        Assert.That(client.LastSetRequest?.deactivateModules, Is.Null);
    }

    [Test]
    public async ValueTask GetSummaryAsync_JoinsCounters_AndOmitsAMissingThreadName()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        var useCase = new ProfilerUseCase(client);

        // Act
        await useCase.GetSummaryAsync(5, "", ["Batches Count", "GPU Frame Time"], 0, CancellationToken.None);

        // Assert
        Assert.That(client.LastSummaryRequest?.markerCount, Is.EqualTo(5));
        Assert.That(client.LastSummaryRequest?.threadName, Is.Null);
        Assert.That(client.LastSummaryRequest?.counters, Is.EqualTo("Batches Count,GPU Frame Time"));
        Assert.That(client.LastSummaryRequest?.callStackCount, Is.EqualTo(0));
    }

    private sealed class FakeUnityEditorClient : IUnityEditorClient
    {
        public bool DomainReloading { get; init; }
        public SetProfilerSettingsRequest? LastSetRequest { get; private set; }
        public GetProfilerSummaryRequest? LastSummaryRequest { get; private set; }
        public List<string> Calls { get; } = [];

        public ValueTask WaitForServerAsync(CancellationToken cancellationToken = default)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask<TRes> PostAsync<TReq, TRes>(string route, TReq? request = null,
            CancellationToken cancellationToken = default) where TReq : class
        {
            Calls.Add(route);
            if (route != ApiRoutes.ProfilerSettings)
            {
                throw new InvalidOperationException("Unexpected PostAsync call.");
            }

            LastSetRequest = request as SetProfilerSettingsRequest;
            object response = new SetProfilerSettingsResponse { domainReloading = DomainReloading };
            return new ValueTask<TRes>((TRes)response);
        }

        public ValueTask<TRes> GetAsync<TReq, TRes>(string route, TReq? request = null,
            CancellationToken cancellationToken = default) where TReq : class
        {
            Calls.Add(route);
            object response = route switch
            {
                ApiRoutes.Status => new GetEditorStatusResponse(false, false, false),
                ApiRoutes.ProfilerSettings => new GetProfilerSettingsResponse(),
                ApiRoutes.ProfilerSummary => new GetProfilerSummaryResponse(),
                _ => throw new InvalidOperationException("Unexpected GetAsync call.")
            };
            if (route == ApiRoutes.ProfilerSummary)
            {
                LastSummaryRequest = request as GetProfilerSummaryRequest;
            }

            return new ValueTask<TRes>((TRes)response);
        }
    }
}
