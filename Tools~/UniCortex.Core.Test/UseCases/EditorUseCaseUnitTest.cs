using System.Net;
using NUnit.Framework;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.UseCases;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.UseCases;

[TestFixture]
public class EditorUseCaseUnitTest
{
    [Test]
    public async ValueTask ReloadDomainAsync_WaitsForStatusAfterDomainReloadRequest()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        var useCase = new EditorUseCase(client);

        // Act
        var message = await useCase.ReloadDomainAsync(CancellationToken.None);

        // Assert
        Assert.That(message, Does.Contain("completed"));
        Assert.That(client.Calls, Is.EqualTo(new[] { ApiRoutes.DomainReload, ApiRoutes.Status }));
    }

    [Test]
    public void ReloadDomainAsync_Throws_WhenDomainReloadRequestFails()
    {
        // Arrange
        var client = new FakeUnityEditorClient
        {
            DomainReloadException = new HttpRequestException("Script compilation failed", null,
                HttpStatusCode.BadRequest)
        };
        var useCase = new EditorUseCase(client);

        // Act
        var ex = Assert.ThrowsAsync<HttpRequestException>(async () =>
            await useCase.ReloadDomainAsync(CancellationToken.None));

        // Assert
        Assert.That(ex!.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(client.Calls, Is.EqualTo(new[] { ApiRoutes.DomainReload }));
    }

    [Test]
    public async ValueTask GetActivePlatformAsync_ReturnsActiveBuildTarget()
    {
        // Arrange
        var client = new FakeUnityEditorClient { ActiveBuildTarget = "Android" };
        var useCase = new EditorUseCase(client);

        // Act
        var message = await useCase.GetActivePlatformAsync(CancellationToken.None);

        // Assert
        Assert.That(message, Is.EqualTo("Active platform: Android"));
        Assert.That(client.Calls, Is.EqualTo(new[] { ApiRoutes.Platform }));
    }

    [Test]
    public async ValueTask SwitchPlatformAsync_WaitsForStatusAfterSwitch()
    {
        // Arrange
        var client = new FakeUnityEditorClient { ActiveBuildTarget = "StandaloneOSX" };
        var useCase = new EditorUseCase(client);

        // Act
        var message = await useCase.SwitchPlatformAsync("Android", CancellationToken.None);

        // Assert
        Assert.That(message, Does.Contain("from StandaloneOSX to Android"));
        Assert.That(client.LastSwitchPlatformRequest?.buildTarget, Is.EqualTo("Android"));
        Assert.That(client.Calls, Is.EqualTo(new[] { ApiRoutes.PlatformSwitch, ApiRoutes.Status }));
    }

    [Test]
    public async ValueTask SwitchPlatformAsync_DoesNotWaitForStatus_WhenPlatformIsAlreadyActive()
    {
        // Arrange
        var client = new FakeUnityEditorClient { ActiveBuildTarget = "Android" };
        var useCase = new EditorUseCase(client);

        // Act
        var message = await useCase.SwitchPlatformAsync("Android", CancellationToken.None);

        // Assert
        Assert.That(message, Does.Contain("already Android"));
        Assert.That(client.Calls, Is.EqualTo(new[] { ApiRoutes.PlatformSwitch }));
    }

    [Test]
    public async ValueTask EnterPlayModeAsync_WaitsWhileEditorIsEnteringPlayMode()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        client.Statuses.Enqueue(new GetEditorStatusResponse(false, false, false));
        client.Statuses.Enqueue(new GetEditorStatusResponse(false, false, true));
        client.Statuses.Enqueue(new GetEditorStatusResponse(false, false, true));
        client.Statuses.Enqueue(new GetEditorStatusResponse(true, false, true));
        var useCase = new EditorUseCase(client) { PlayModePollInterval = TimeSpan.Zero };

        // Act
        var message = await useCase.EnterPlayModeAsync(CancellationToken.None);

        // Assert
        Assert.That(message, Is.EqualTo("Play mode started successfully."));
        Assert.That(client.Statuses, Is.Empty);
    }

    [Test]
    public void EnterPlayModeAsync_Throws_WhenEditorDoesNotEnterPlayMode()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        client.Statuses.Enqueue(new GetEditorStatusResponse(false, false, false));
        client.Statuses.Enqueue(new GetEditorStatusResponse(false, false, true));
        client.Statuses.Enqueue(new GetEditorStatusResponse(false, false, false));
        var useCase = new EditorUseCase(client) { PlayModePollInterval = TimeSpan.Zero };

        // Act
        var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await useCase.EnterPlayModeAsync(CancellationToken.None));

        // Assert
        Assert.That(ex!.Message, Does.Contain("did not enter play mode"));
        Assert.That(ex.Message, Does.Contain("compile errors"));
        Assert.That(client.Statuses, Is.Empty);
    }

    [Test]
    public async ValueTask ExitPlayModeAsync_WaitsWhileEditorIsExitingPlayMode()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        client.Statuses.Enqueue(new GetEditorStatusResponse(true, false, true));
        client.Statuses.Enqueue(new GetEditorStatusResponse(true, false, false));
        client.Statuses.Enqueue(new GetEditorStatusResponse(false, false, false));
        var useCase = new EditorUseCase(client) { PlayModePollInterval = TimeSpan.Zero };

        // Act
        var message = await useCase.ExitPlayModeAsync(CancellationToken.None);

        // Assert
        Assert.That(message, Is.EqualTo("Play mode stopped successfully."));
        Assert.That(client.Statuses, Is.Empty);
    }

    [Test]
    public async ValueTask ExitPlayModeAsync_WaitsUntilEditorStartsExitingPlayMode()
    {
        // Arrange
        // After isPlaying is set to false, isPlayingOrWillChangePlaymode stays true until the Editor starts exiting.
        var client = new FakeUnityEditorClient();
        client.Statuses.Enqueue(new GetEditorStatusResponse(true, false, true));
        client.Statuses.Enqueue(new GetEditorStatusResponse(true, false, true));
        client.Statuses.Enqueue(new GetEditorStatusResponse(true, false, true));
        client.Statuses.Enqueue(new GetEditorStatusResponse(true, false, false));
        client.Statuses.Enqueue(new GetEditorStatusResponse(false, false, false));
        var useCase = new EditorUseCase(client) { PlayModePollInterval = TimeSpan.Zero };

        // Act
        var message = await useCase.ExitPlayModeAsync(CancellationToken.None);

        // Assert
        Assert.That(message, Is.EqualTo("Play mode stopped successfully."));
        Assert.That(client.Statuses, Is.Empty);
    }

    [Test]
    public async ValueTask ReloadDomainAsync_WarnsAndSuggestsRestart_WhenReloadWasSlow()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        client.Statuses.Enqueue(new GetEditorStatusResponse(false, false, false, 57_600, 500));
        var useCase = new EditorUseCase(client);

        // Act
        var message = await useCase.ReloadDomainAsync(CancellationToken.None);

        // Assert
        Assert.That(message, Is.EqualTo(
            "Domain reload completed successfully.\nThe last domain reload took 57.6 s, 115 times as long as the " +
            "fastest one since the Unity Editor started (0.5 s). Domain reloads can get slower the longer the " +
            "Editor runs; restarting the Unity Editor may make them fast again."));
    }

    [TestCase(9_999, 500, TestName = "GetEditorStatusAsync_DoesNotWarn_WhenReloadTookUnder10Seconds")]
    [TestCase(20_000, 7_000, TestName = "GetEditorStatusAsync_DoesNotWarn_WhenReloadWasUnder3TimesTheFastest")]
    [TestCase(0, 0, TestName = "GetEditorStatusAsync_DoesNotWarn_WhenNoReloadWasMeasured")]
    public async ValueTask GetEditorStatusAsync_DoesNotWarn(long lastMilliseconds, long fastestMilliseconds)
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        client.Statuses.Enqueue(new GetEditorStatusResponse(false, false, false, lastMilliseconds,
            fastestMilliseconds));
        var useCase = new EditorUseCase(client);

        // Act
        var message = await useCase.GetEditorStatusAsync(CancellationToken.None);

        // Assert
        Assert.That(message, Is.EqualTo("Editor is in edit mode."));
    }

    [Test]
    public async ValueTask GetEditorStatusAsync_Warns_WhenReloadWasSlow()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        client.Statuses.Enqueue(new GetEditorStatusResponse(true, false, true, 30_000, 10_000));
        var useCase = new EditorUseCase(client);

        // Act
        var message = await useCase.GetEditorStatusAsync(CancellationToken.None);

        // Assert
        Assert.That(message, Does.StartWith("Editor is in play mode.\nThe last domain reload took 30.0 s, 3 times"));
    }

        private sealed class FakeUnityEditorClient : IUnityEditorClient
    {
        public Exception? DomainReloadException { get; init; }
        public string ActiveBuildTarget { get; set; } = "StandaloneOSX";
        public SwitchPlatformRequest? LastSwitchPlatformRequest { get; private set; }
        public List<string> Calls { get; } = [];
        // Answers of GET /editor/status in order; the Editor is in edit mode after them.
        public Queue<GetEditorStatusResponse> Statuses { get; } = new();

        public ValueTask WaitForServerAsync(CancellationToken cancellationToken = default)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask<TRes> PostAsync<TReq, TRes>(string route, TReq? request = null,
            CancellationToken cancellationToken = default) where TReq : class
        {
            Calls.Add(route);
            if (route == ApiRoutes.Play)
            {
                object playResponse = new PlayResponse(true);
                return new ValueTask<TRes>((TRes)playResponse);
            }

            if (route == ApiRoutes.Stop)
            {
                object stopResponse = new StopResponse(true);
                return new ValueTask<TRes>((TRes)stopResponse);
            }

            if (route == ApiRoutes.PlatformSwitch)
            {
                LastSwitchPlatformRequest = request as SwitchPlatformRequest;
                var previousBuildTarget = ActiveBuildTarget;
                ActiveBuildTarget = LastSwitchPlatformRequest!.buildTarget;
                object switchResponse = new SwitchPlatformResponse(previousBuildTarget, ActiveBuildTarget);
                return new ValueTask<TRes>((TRes)switchResponse);
            }

            if (route != ApiRoutes.DomainReload)
            {
                throw new InvalidOperationException("Unexpected PostAsync call.");
            }

            if (DomainReloadException != null)
            {
                throw DomainReloadException;
            }

            object response = new DomainReloadResponse(true);
            return new ValueTask<TRes>((TRes)response);
        }

        public ValueTask<TRes> GetAsync<TReq, TRes>(string route, TReq? request = null,
            CancellationToken cancellationToken = default) where TReq : class
        {
            Calls.Add(route);
            if (route == ApiRoutes.Platform)
            {
                object platformResponse = new GetActivePlatformResponse(ActiveBuildTarget);
                return new ValueTask<TRes>((TRes)platformResponse);
            }

            if (route != ApiRoutes.Status)
            {
                throw new InvalidOperationException("Unexpected GetAsync call.");
            }

            object response = Statuses.Count > 0
                ? Statuses.Dequeue()
                : new GetEditorStatusResponse(false, false, false);
            return new ValueTask<TRes>((TRes)response);
        }
    }
}
