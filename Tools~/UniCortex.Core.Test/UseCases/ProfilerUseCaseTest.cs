using System.Text.Json;
using NUnit.Framework;
using UniCortex.Core.Test.Fixtures;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.UseCases;

[TestFixture]
public class ProfilerUseCaseTest
{
    // Unity's Temp folder is not imported as assets and is not committed.
    private const string RelativeSavePath = "Temp/UniCortexProfilerUseCaseTest/capture.data";

    private const string CurrentSettingsPrefix = "Current settings: ";

    private UnityEditorFixture _fixture = null!;

    /// <summary>
    /// Settings to restore after the test, set by tests that change them.
    /// </summary>
    private JsonDocument? _settingsToRestore;

    [OneTimeSetUp]
    public async ValueTask OneTimeSetUp()
    {
        _fixture = await UnityEditorFixture.CreateAsync();
    }

    [TearDown]
    public async ValueTask TearDown()
    {
        await _fixture.ProfilerUseCase.StopRecordingAsync(null, CancellationToken.None);
        var directory = Path.GetDirectoryName(GetProjectFilePath(RelativeSavePath))!;
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }

        if (_settingsToRestore != null)
        {
            await RestoreSettingsAsync(_settingsToRestore.RootElement);
            _settingsToRestore.Dispose();
            _settingsToRestore = null;
        }
    }

    [Test]
    public async ValueTask RecordInPlayMode_ThenSummary_ReturnsFramesMarkersAndCounters()
    {
        // Arrange
        await RecordInPlayModeAsync();

        // Act
        var json = await _fixture.ProfilerUseCase.GetSummaryAsync(3, null, ["Batches Count", "Total Used Memory"],
            10, CancellationToken.None);

        // Assert
        using var summary = JsonDocument.Parse(json);
        var root = summary.RootElement;
        Assert.That(root.GetProperty("isRecording").GetBoolean(), Is.False);
        Assert.That(root.GetProperty("threadName").GetString(), Is.EqualTo("Main Thread"));
        Assert.That(root.GetProperty("frameCount").GetInt32(), Is.GreaterThan(0));
        Assert.That(root.GetProperty("cpuFrameTimeMaxMs").GetSingle(),
            Is.GreaterThanOrEqualTo(root.GetProperty("cpuFrameTimeAverageMs").GetSingle()));
        var markers = root.GetProperty("markers");
        Assert.That(markers.GetArrayLength(), Is.InRange(1, 3));
        Assert.That(markers[0].GetProperty("name").GetString(), Is.Not.Empty);
        var counters = root.GetProperty("counters");
        Assert.That(counters.GetArrayLength(), Is.EqualTo(2));
        Assert.That(counters[0].GetProperty("name").GetString(), Is.EqualTo("Batches Count"));
        Assert.That(counters[0].GetProperty("unit").GetString(), Is.EqualTo("Count"));
        Assert.That(counters[1].GetProperty("name").GetString(), Is.EqualTo("Total Used Memory"));
        Assert.That(counters[1].GetProperty("unit").GetString(), Is.EqualTo("Bytes"));
        Assert.That(counters[1].GetProperty("last").GetDouble(), Is.GreaterThan(0));
    }

    [Test]
    public async ValueTask RecordInPlayMode_ThenSummaryOfRenderThread_SummarizesThatThread()
    {
        // Arrange
        await RecordInPlayModeAsync();

        // Act
        var json = await _fixture.ProfilerUseCase.GetSummaryAsync(3, "Render Thread", null, 0,
            CancellationToken.None);

        // Assert
        using var summary = JsonDocument.Parse(json);
        var root = summary.RootElement;
        Assert.That(root.GetProperty("threadName").GetString(), Is.EqualTo("Render Thread"));
        Assert.That(root.GetProperty("markers").GetArrayLength(), Is.GreaterThan(0));
        Assert.That(root.GetProperty("callStacks").GetArrayLength(), Is.EqualTo(0));
    }

    [Test]
    public async ValueTask RecordInPlayMode_ThenSummaryOfUnknownThread_ThrowsListingRecordedThreads()
    {
        // Arrange
        await RecordInPlayModeAsync();

        // Act
        var ex = Assert.ThrowsAsync<HttpRequestException>(async () =>
            await _fixture.ProfilerUseCase.GetSummaryAsync(3, "No Such Thread", null, 10, CancellationToken.None));

        // Assert
        Assert.That(ex!.Message, Does.Contain("Recorded threads: Main Thread"));
    }

    [Test]
    public async ValueTask RecordInPlayMode_ThenSummaryWithUnknownCounter_ThrowsListingRecordedCounters()
    {
        // Arrange
        await RecordInPlayModeAsync();

        // Act
        var ex = Assert.ThrowsAsync<HttpRequestException>(async () =>
            await _fixture.ProfilerUseCase.GetSummaryAsync(3, null, ["No Such Counter"], 10,
                CancellationToken.None));

        // Assert
        Assert.That(ex!.Message, Does.Contain("'No Such Counter'"));
        Assert.That(ex.Message, Does.Contain("Batches Count"));
    }

    [Test]
    public async ValueTask RecordWithGcAllocCallStacks_ThenSummary_ListsWhereAllocationsWereMade()
    {
        // Arrange
        _settingsToRestore = await GetSettingsAsync();
        await _fixture.ProfilerUseCase.SetSettingsAsync(null, [ProfilerCallStackKinds.GCAlloc], null, null,
            CancellationToken.None);
        // A click makes InputSystemDebug.Update in the sample scene log a formatted message, which allocates.
        await RecordInPlayModeAsync(() => _fixture.InputUseCase.ClickMouseAsync(100f, 100f, null,
            MouseButton.Left, null, CancellationToken.None));

        // Act
        var json = await _fixture.ProfilerUseCase.GetSummaryAsync(3, null, null, 100, CancellationToken.None);

        // Assert
        using var summary = JsonDocument.Parse(json);
        var callStacks = summary.RootElement.GetProperty("callStacks").EnumerateArray().ToArray();
        var fromInputSystemDebug = callStacks.Where(callStack => callStack.GetProperty("frames").EnumerateArray()
            .Any(frame => frame.GetProperty("method").GetString()!.Contains("InputSystemDebug.Update"))).ToArray();
        Assert.That(fromInputSystemDebug, Is.Not.Empty);
        Assert.That(fromInputSystemDebug[0].GetProperty("marker").GetString(), Is.EqualTo("GC.Alloc"));
        Assert.That(fromInputSystemDebug[0].GetProperty("totalBytes").GetInt64(), Is.GreaterThan(0));
    }

    [Test]
    public async ValueTask StopRecording_WithRelativeSavePath_SavesUnderTheProjectRoot()
    {
        // Arrange
        await _fixture.SceneUseCase.OpenAsync(TestConstants.SampleScenePath, CancellationToken.None);
        await _fixture.EditorUseCase.EnterPlayModeAsync(CancellationToken.None);
        try
        {
            await _fixture.ProfilerUseCase.StartRecordingAsync(CancellationToken.None);
            await Task.Delay(TimeSpan.FromSeconds(1));

            // Act
            var result = await _fixture.ProfilerUseCase.StopRecordingAsync(RelativeSavePath, CancellationToken.None);

            // Assert
            var expectedPath = GetProjectFilePath(RelativeSavePath);
            Assert.That(result, Does.Contain("capture.data"));
            Assert.That(File.Exists(expectedPath), Is.True);
            Assert.That(new FileInfo(expectedPath).Length, Is.GreaterThan(0));
        }
        finally
        {
            await _fixture.EditorUseCase.ExitPlayModeAsync(CancellationToken.None);
        }
    }

    [Test]
    public void StopRecording_WithSavePathNotEndingWithData_Throws()
    {
        // Act & Assert
        Assert.ThrowsAsync<HttpRequestException>(async () =>
            await _fixture.ProfilerUseCase.StopRecordingAsync("capture.raw", CancellationToken.None));
    }

    [Test]
    public async ValueTask StopRecording_WithSavePathOutsideProject_ThrowsWithoutStopping()
    {
        // Arrange
        var savePath = Path.Combine(Path.GetTempPath(), $"UniCortexProfilerUseCaseTest_{Guid.NewGuid():N}.data");
        await _fixture.ProfilerUseCase.StartRecordingAsync(CancellationToken.None);
        try
        {
            // Act & Assert
            Assert.ThrowsAsync<HttpRequestException>(async () =>
                await _fixture.ProfilerUseCase.StopRecordingAsync(savePath, CancellationToken.None));
            Assert.That(File.Exists(savePath), Is.False);
        }
        finally
        {
            await _fixture.ProfilerUseCase.StopRecordingAsync(null, CancellationToken.None);
        }
    }

    [Test]
    public void GetSummary_WithMarkerCountZero_Throws()
    {
        // Act & Assert
        Assert.ThrowsAsync<HttpRequestException>(async () =>
            await _fixture.ProfilerUseCase.GetSummaryAsync(0, null, null, 10, CancellationToken.None));
    }

    [Test]
    public async ValueTask GetSettings_ReturnsModulesOfTheProfilerWindow()
    {
        // Act
        using var settings = await GetSettingsAsync();

        // Assert
        var modules = settings.RootElement.GetProperty("modules").EnumerateArray()
            .Select(module => module.GetProperty("name").GetString()).ToArray();
        Assert.That(modules, Does.Contain("CPU Usage"));
        Assert.That(settings.RootElement.TryGetProperty("deepProfiling", out _), Is.True);
    }

    [Test]
    public async ValueTask SetSettings_DeactivatingAModule_ReturnsItInactive()
    {
        // Arrange
        _settingsToRestore = await GetSettingsAsync();
        var module = _settingsToRestore.RootElement.GetProperty("modules").EnumerateArray()
            .Select(m => m.GetProperty("name").GetString()!)
            .First(name => name != "CPU Usage");

        // Act
        var message = await _fixture.ProfilerUseCase.SetSettingsAsync(null, null, null, [module],
            CancellationToken.None);

        // Assert
        Assert.That(message, Does.StartWith("Profiler settings changed."));
        using var settings = ParseCurrentSettings(message);
        var entry = settings.RootElement.GetProperty("modules").EnumerateArray()
            .Single(m => m.GetProperty("name").GetString() == module);
        Assert.That(entry.GetProperty("active").GetBoolean(), Is.False);
    }

    [Test]
    public void SetSettings_WithUnknownModule_Throws()
    {
        // Act
        var ex = Assert.ThrowsAsync<HttpRequestException>(async () =>
            await _fixture.ProfilerUseCase.SetSettingsAsync(null, null, ["No Such Module"], null,
                CancellationToken.None));

        // Assert
        Assert.That(ex!.Message, Does.Contain("Profiler module not found: 'No Such Module'"));
    }

    [Test]
    public async ValueTask SetSettings_ChangingDeepProfile_ReloadsScriptsAndWaits()
    {
        // Arrange
        _settingsToRestore = await GetSettingsAsync();
        var deepProfiling = _settingsToRestore.RootElement.GetProperty("deepProfiling").GetBoolean();

        // Act
        var message = await _fixture.ProfilerUseCase.SetSettingsAsync(!deepProfiling, null, null, null,
            CancellationToken.None);

        // Assert
        Assert.That(message, Does.Contain("scripts were reloaded"));
        using var settings = ParseCurrentSettings(message);
        Assert.That(settings.RootElement.GetProperty("deepProfiling").GetBoolean(), Is.EqualTo(!deepProfiling));
    }

    /// <summary>
    /// Records the sample scene in Play Mode for a second, then runs whileRecording and stops. whileRecording runs
    /// last because the Profiler keeps only the last 300 frames, under a second in the sample scene.
    /// </summary>
    private async ValueTask RecordInPlayModeAsync(Func<ValueTask<string>>? whileRecording = null)
    {
        await _fixture.SceneUseCase.OpenAsync(TestConstants.SampleScenePath, CancellationToken.None);
        await _fixture.EditorUseCase.EnterPlayModeAsync(CancellationToken.None);
        try
        {
            var started = await _fixture.ProfilerUseCase.StartRecordingAsync(CancellationToken.None);
            // The target is whatever the Profiler window has selected, so only its presence is checked.
            Assert.That(started, Does.Contain("Target: "));
            await Task.Delay(TimeSpan.FromSeconds(1));
            if (whileRecording != null)
            {
                await whileRecording();
            }

            await _fixture.ProfilerUseCase.StopRecordingAsync(null, CancellationToken.None);
        }
        finally
        {
            await _fixture.EditorUseCase.ExitPlayModeAsync(CancellationToken.None);
        }
    }

    private async ValueTask<JsonDocument> GetSettingsAsync()
    {
        return JsonDocument.Parse(await _fixture.ProfilerUseCase.GetSettingsAsync(CancellationToken.None));
    }

    private async ValueTask RestoreSettingsAsync(JsonElement settings)
    {
        var modules = settings.GetProperty("modules").EnumerateArray().ToArray();
        await _fixture.ProfilerUseCase.SetSettingsAsync(
            settings.GetProperty("deepProfiling").GetBoolean(),
            settings.GetProperty("callStacks").EnumerateArray().Select(kind => kind.GetString()!).ToArray(),
            modules.Where(m => m.GetProperty("active").GetBoolean())
                .Select(m => m.GetProperty("name").GetString()!).ToArray(),
            modules.Where(m => !m.GetProperty("active").GetBoolean())
                .Select(m => m.GetProperty("name").GetString()!).ToArray(),
            CancellationToken.None);
    }

    private static JsonDocument ParseCurrentSettings(string message)
    {
        var index = message.IndexOf(CurrentSettingsPrefix, StringComparison.Ordinal);
        Assert.That(index, Is.GreaterThanOrEqualTo(0));
        return JsonDocument.Parse(message[(index + CurrentSettingsPrefix.Length)..]);
    }

    private static string GetProjectFilePath(string relativePath)
    {
        var projectPath = Environment.GetEnvironmentVariable("UNICORTEX_PROJECT_PATH")!;
        return Path.Combine(projectPath, relativePath);
    }
}
