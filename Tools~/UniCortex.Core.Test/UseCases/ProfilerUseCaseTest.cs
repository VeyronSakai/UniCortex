using System.Text.Json;
using NUnit.Framework;
using UniCortex.Core.Test.Fixtures;

namespace UniCortex.Core.Test.UseCases;

[TestFixture]
public class ProfilerUseCaseTest
{
    // Unity's Temp folder is not imported as assets and is not committed.
    private const string RelativeSavePath = "Temp/UniCortexProfilerUseCaseTest/capture.data";

    private UnityEditorFixture _fixture = null!;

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
    }

    [Test]
    public async ValueTask RecordInPlayMode_ThenSummary_ReturnsFramesAndMarkers()
    {
        // Arrange
        await _fixture.SceneUseCase.OpenAsync(TestConstants.SampleScenePath, CancellationToken.None);
        await _fixture.EditorUseCase.EnterPlayModeAsync(CancellationToken.None);
        try
        {
            var started = await _fixture.ProfilerUseCase.StartRecordingAsync(CancellationToken.None);
            // The target is whatever the Profiler window has selected, so only its presence is checked.
            Assert.That(started, Does.Contain("Target: "));
            await Task.Delay(TimeSpan.FromSeconds(1));
            await _fixture.ProfilerUseCase.StopRecordingAsync(null, CancellationToken.None);

            // Act
            var json = await _fixture.ProfilerUseCase.GetSummaryAsync(3, CancellationToken.None);

            // Assert
            using var summary = JsonDocument.Parse(json);
            var root = summary.RootElement;
            Assert.That(root.GetProperty("isRecording").GetBoolean(), Is.False);
            Assert.That(root.GetProperty("frameCount").GetInt32(), Is.GreaterThan(0));
            Assert.That(root.GetProperty("cpuFrameTimeMaxMs").GetSingle(),
                Is.GreaterThanOrEqualTo(root.GetProperty("cpuFrameTimeAverageMs").GetSingle()));
            var markers = root.GetProperty("markers");
            Assert.That(markers.GetArrayLength(), Is.InRange(1, 3));
            Assert.That(markers[0].GetProperty("name").GetString(), Is.Not.Empty);
        }
        finally
        {
            await _fixture.EditorUseCase.ExitPlayModeAsync(CancellationToken.None);
        }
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
    public void GetSummary_WithMarkerCountZero_Throws()
    {
        // Act & Assert
        Assert.ThrowsAsync<HttpRequestException>(async () =>
            await _fixture.ProfilerUseCase.GetSummaryAsync(0, CancellationToken.None));
    }

    private static string GetProjectFilePath(string relativePath)
    {
        var projectPath = Environment.GetEnvironmentVariable("UNICORTEX_PROJECT_PATH")!;
        return Path.Combine(projectPath, relativePath);
    }
}
