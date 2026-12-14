using System.Text.Json;
using NUnit.Framework;
using UniCortex.Core.Domains;
using UniCortex.Core.Test.Fixtures;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.UseCases;

[TestFixture]
public class AudioMixerUseCaseTest
{
    private const string TestAssetPath = "Assets/AudioMixerUseCaseTest.mixer";
    private const string TestScenePath = "Assets/Scenes/AudioMixerUseCaseTestScene.unity";

    private static readonly JsonSerializerOptions s_jsonOptions = JsonOptions.Default;
    private UnityEditorFixture _fixture = null!;

    [OneTimeSetUp]
    public async ValueTask OneTimeSetUp()
    {
        _fixture = await UnityEditorFixture.CreateAsync();
    }

    // Some tests create GameObjects, so each test runs in its own scene and leaves SampleScene unchanged: a
    // SampleScene with unsaved changes makes the next test class fail to create or open a scene.
    [SetUp]
    public async ValueTask SetUp()
    {
        await _fixture.SceneUseCase.CreateAsync(TestScenePath, CancellationToken.None);
        await _fixture.AssetUseCase.RefreshAsync(CancellationToken.None);
        await _fixture.EditorUseCase.SaveAsync(CancellationToken.None);
    }

    [TearDown]
    public async ValueTask TearDown()
    {
        // Discard the test's changes: open_scene fails while a scene has unsaved changes.
        await _fixture.SceneUseCase.DiscardChangesAsync(CancellationToken.None);
        // Open SampleScene first so the test scene is unloaded from Unity before its file is deleted.
        await _fixture.SceneUseCase.OpenAsync(TestConstants.SampleScenePath, CancellationToken.None);
        UnityEditorFixture.DeleteAssetFile(TestScenePath);
        UnityEditorFixture.DeleteAssetFile(TestAssetPath);
        await _fixture.AssetUseCase.RefreshAsync(CancellationToken.None);
    }

    private async ValueTask<GetAudioMixerResponse> GetMixerAsync(CancellationToken ct)
    {
        var json = await _fixture.AudioMixerUseCase.GetAsync(TestAssetPath, ct);
        return JsonSerializer.Deserialize<GetAudioMixerResponse>(json, s_jsonOptions)!;
    }

    [Test]
    public async ValueTask Create_ThenGet_ReturnsMasterGroupAndSnapshot()
    {
        // Arrange
        var ct = CancellationToken.None;

        // Act
        var json = await _fixture.AudioMixerUseCase.CreateAsync(TestAssetPath, ct);

        // Assert
        var response = JsonSerializer.Deserialize<CreateAudioMixerResponse>(json, s_jsonOptions)!;
        Assert.That(response.success, Is.True);
        var mixer = await GetMixerAsync(ct);
        Assert.That(mixer.groups.Select(g => g.path), Is.EqualTo(new[] { "Master" }));
        Assert.That(mixer.snapshots, Has.Count.EqualTo(1));
        Assert.That(mixer.exposedParameters, Is.Empty);
    }

    [Test]
    public async ValueTask AddGroup_ThenExposeVolume_ReturnsGroupsAndExposedParameters()
    {
        // Arrange
        var ct = CancellationToken.None;
        await _fixture.AudioMixerUseCase.CreateAsync(TestAssetPath, ct);

        // Act
        var addMusic = await _fixture.AudioMixerUseCase.AddGroupAsync(TestAssetPath, "Music", null, ct);
        await _fixture.AudioMixerUseCase.AddGroupAsync(TestAssetPath, "Effect", "Master", ct);
        await _fixture.AudioMixerUseCase.ExposeParameterAsync(TestAssetPath, "Music", "volume", "MusicVolume",
            cancellationToken: ct);
        await _fixture.AudioMixerUseCase.ExposeParameterAsync(TestAssetPath, "Master/Effect", "volume",
            "EffectVolume", cancellationToken: ct);

        // Assert
        Assert.That(addMusic, Does.Contain("Master/Music"));
        var mixer = await GetMixerAsync(ct);
        Assert.That(mixer.groups.Select(g => g.path),
            Is.EqualTo(new[] { "Master", "Master/Music", "Master/Effect" }));
        Assert.That(mixer.exposedParameters.Select(p => (p.name, p.groupPath, p.parameter)),
            Is.EquivalentTo(new[]
            {
                ("MusicVolume", "Master/Music", "volume"),
                ("EffectVolume", "Master/Effect", "volume")
            }));
    }

    [Test]
    public async ValueTask AddGroup_WithUnknownParent_ReturnsError()
    {
        // Arrange
        var ct = CancellationToken.None;
        await _fixture.AudioMixerUseCase.CreateAsync(TestAssetPath, ct);

        // Act & Assert
        Assert.ThrowsAsync<HttpRequestException>(async () =>
            await _fixture.AudioMixerUseCase.AddGroupAsync(TestAssetPath, "Music", "Missing", ct));
    }

    [Test]
    public async ValueTask RenameGroup_ThenRemoveGroup_UpdatesGroups()
    {
        // Arrange
        var ct = CancellationToken.None;
        await _fixture.AudioMixerUseCase.CreateAsync(TestAssetPath, ct);
        await _fixture.AudioMixerUseCase.AddGroupAsync(TestAssetPath, "Music", null, ct);
        await _fixture.AudioMixerUseCase.AddGroupAsync(TestAssetPath, "BGM", "Music", ct);

        // Act
        var renamed = await _fixture.AudioMixerUseCase.RenameGroupAsync(TestAssetPath, "Music", "Songs", ct);
        var afterRename = await GetMixerAsync(ct);
        var removed = await _fixture.AudioMixerUseCase.RemoveGroupAsync(TestAssetPath, "Master/Songs", ct);

        // Assert
        Assert.That(renamed, Does.Contain("Master/Songs"));
        Assert.That(afterRename.groups.Select(g => g.path),
            Is.EqualTo(new[] { "Master", "Master/Songs", "Master/Songs/BGM" }));
        Assert.That(removed, Does.Contain("Master/Songs/BGM"));
        var mixer = await GetMixerAsync(ct);
        Assert.That(mixer.groups.Select(g => g.path), Is.EqualTo(new[] { "Master" }));
    }

    [Test]
    public async ValueTask AddEffect_ThenSetAndExposeParameters_ReturnsEffectsAndValues()
    {
        // Arrange
        var ct = CancellationToken.None;
        await _fixture.AudioMixerUseCase.CreateAsync(TestAssetPath, ct);
        await _fixture.AudioMixerUseCase.AddGroupAsync(TestAssetPath, "Music", null, ct);
        await _fixture.AudioMixerUseCase.AddGroupAsync(TestAssetPath, "Voice", null, ct);

        // Act
        await _fixture.AudioMixerUseCase.AddEffectAsync(TestAssetPath, "Music", "Lowpass", cancellationToken: ct);
        await _fixture.AudioMixerUseCase.AddEffectAsync(TestAssetPath, "Music", "Duck Volume",
            cancellationToken: ct);
        await _fixture.AudioMixerUseCase.AddEffectAsync(TestAssetPath, "Voice", "Send", sendTargetGroup: "Music",
            cancellationToken: ct);
        await _fixture.AudioMixerUseCase.SetParameterValueAsync(TestAssetPath, "Music", "volume", -6f,
            cancellationToken: ct);
        await _fixture.AudioMixerUseCase.SetParameterValueAsync(TestAssetPath, "Music", "Cutoff freq", 800f,
            effectIndex: 1, cancellationToken: ct);
        await _fixture.AudioMixerUseCase.SetParameterValueAsync(TestAssetPath, "Voice", "mix", 0f, effectIndex: 1,
            cancellationToken: ct);
        await _fixture.AudioMixerUseCase.ExposeParameterAsync(TestAssetPath, "Music", "Cutoff freq", "MusicCutoff",
            effectIndex: 1, cancellationToken: ct);

        // Assert
        var mixer = await GetMixerAsync(ct);
        var music = mixer.groups.Single(g => g.path == "Master/Music");
        Assert.That(music.volume, Is.EqualTo(new[] { -6f }));
        Assert.That(music.effects.Select(e => e.name), Is.EqualTo(new[] { "Attenuation", "Lowpass", "Duck Volume" }));
        Assert.That(music.effects[1].parameters.Single(p => p.name == "Cutoff freq").values,
            Is.EqualTo(new[] { 800f }));
        var send = mixer.groups.Single(g => g.path == "Master/Voice").effects[1];
        Assert.That((send.name, send.sendTargetGroup, send.sendTargetEffectIndex),
            Is.EqualTo(("Send", "Master/Music", 2)));
        Assert.That(send.parameters.Single(p => p.name == AudioMixerParameters.Mix).values,
            Is.EqualTo(new[] { 0f }));
        Assert.That(mixer.exposedParameters.Select(p => (p.name, p.groupPath, p.effectIndex, p.parameter)),
            Is.EqualTo(new[] { ("MusicCutoff", "Master/Music", 1, "Cutoff freq") }));
    }

    [Test]
    public async ValueTask SetParameterValue_OutOfRange_ReturnsError()
    {
        // Arrange
        var ct = CancellationToken.None;
        await _fixture.AudioMixerUseCase.CreateAsync(TestAssetPath, ct);

        // Act & Assert
        var exception = Assert.ThrowsAsync<HttpRequestException>(async () =>
            await _fixture.AudioMixerUseCase.SetParameterValueAsync(TestAssetPath, "Master", "volume", 100f,
                cancellationToken: ct));
        Assert.That(exception!.Message, Does.Contain("between -80 and"));
    }

    [Test]
    public async ValueTask AddSnapshot_ThenRemoveStartSnapshot_KeepsValuesOfRemainingSnapshot()
    {
        // Arrange
        var ct = CancellationToken.None;
        await _fixture.AudioMixerUseCase.CreateAsync(TestAssetPath, ct);

        // Act
        await _fixture.AudioMixerUseCase.AddSnapshotAsync(TestAssetPath, "Paused", cancellationToken: ct);
        await _fixture.AudioMixerUseCase.SetParameterValueAsync(TestAssetPath, "Master", "volume", -20f,
            snapshot: "Paused", cancellationToken: ct);
        var afterAdd = await GetMixerAsync(ct);
        var startSnapshot = afterAdd.snapshots.Single(s => s.isStartSnapshot).name;
        var removed = await _fixture.AudioMixerUseCase.RemoveSnapshotAsync(TestAssetPath, startSnapshot, ct);

        // Assert
        Assert.That(afterAdd.snapshots.Select(s => s.name), Is.EqualTo(new[] { startSnapshot, "Paused" }));
        Assert.That(afterAdd.groups[0].volume, Is.EqualTo(new[] { 0f, -20f }));
        Assert.That(removed, Does.Contain("The start snapshot is 'Paused'"));
        var mixer = await GetMixerAsync(ct);
        Assert.That(mixer.snapshots.Select(s => (s.name, s.isStartSnapshot)), Is.EqualTo(new[] { ("Paused", true) }));
        Assert.That(mixer.groups[0].volume, Is.EqualTo(new[] { -20f }));
    }

    [Test]
    public async ValueTask SetAudioSourceOutput_RoutesAudioSourceToGroup()
    {
        // Arrange
        var ct = CancellationToken.None;
        await _fixture.AudioMixerUseCase.CreateAsync(TestAssetPath, ct);
        await _fixture.AudioMixerUseCase.AddGroupAsync(TestAssetPath, "Music", null, ct);
        var createJson = await _fixture.GameObjectUseCase.CreateAsync("AudioMixerUseCaseTestSource",
            cancellationToken: ct);
        var go = JsonSerializer.Deserialize<CreateGameObjectResponse>(createJson, s_jsonOptions)!;

        try
        {
            await _fixture.ComponentUseCase.AddAsync(go.instanceId, "UnityEngine.AudioSource",
                "UnityEngine.AudioModule", ct);

            // Act
            var message = await _fixture.AudioMixerUseCase.SetAudioSourceOutputAsync(go.instanceId,
                TestAssetPath, "Master/Music", cancellationToken: ct);

            // Assert
            Assert.That(message, Does.Contain("Master/Music"));
            var properties = await _fixture.ComponentUseCase.GetPropertiesAsync(go.instanceId,
                "UnityEngine.AudioSource", "UnityEngine.AudioModule", cancellationToken: ct);
            // A sub-asset reference (the mixer group) names the asset that holds it and the sub-asset.
            Assert.That(properties, Does.Contain($"\"reference\":\"{TestAssetPath}: Music ("));
        }
        finally
        {
            await _fixture.GameObjectUseCase.DeleteAsync(go.instanceId, ct);
        }
    }
}
