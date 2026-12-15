using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.Extensions;
using UniCortex.Core.UseCases;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.Fixtures;

public sealed class UnityEditorFixture
{
    public EditorUseCase EditorUseCase { get; }
    public TestUseCase TestUseCase { get; }
    public ConsoleUseCase ConsoleUseCase { get; }
    public SceneUseCase SceneUseCase { get; }
    public GameObjectUseCase GameObjectUseCase { get; }
    public ComponentUseCase ComponentUseCase { get; }
    public PrefabUseCase PrefabUseCase { get; }
    public ScriptableObjectUseCase ScriptableObjectUseCase { get; }
    public AnimationClipUseCase AnimationClipUseCase { get; }
    public AudioMixerUseCase AudioMixerUseCase { get; }
    public AssetUseCase AssetUseCase { get; }
    public ProjectWindowUseCase ProjectWindowUseCase { get; }
    public MenuItemUseCase MenuItemUseCase { get; }
    public MovieRecordingUseCase MovieRecordingUseCase { get; }
    public ProfilerUseCase ProfilerUseCase { get; }
    public SceneViewUseCase SceneViewUseCase { get; }
    public GameViewUseCase GameViewUseCase { get; }

    public InputUseCase InputUseCase { get; }
    public TimelineUseCase TimelineUseCase { get; }
    public ExtensionUseCase ExtensionUseCase { get; }
    public CSharpUseCase CSharpUseCase { get; }
    public string BaseUrl { get; }

    private UnityEditorFixture(ServiceProvider provider, string baseUrl)
    {
        EditorUseCase = provider.GetRequiredService<EditorUseCase>();
        TestUseCase = provider.GetRequiredService<TestUseCase>();
        ConsoleUseCase = provider.GetRequiredService<ConsoleUseCase>();
        SceneUseCase = provider.GetRequiredService<SceneUseCase>();
        GameObjectUseCase = provider.GetRequiredService<GameObjectUseCase>();
        ComponentUseCase = provider.GetRequiredService<ComponentUseCase>();
        PrefabUseCase = provider.GetRequiredService<PrefabUseCase>();
        ScriptableObjectUseCase = provider.GetRequiredService<ScriptableObjectUseCase>();
        AnimationClipUseCase = provider.GetRequiredService<AnimationClipUseCase>();
        AudioMixerUseCase = provider.GetRequiredService<AudioMixerUseCase>();
        AssetUseCase = provider.GetRequiredService<AssetUseCase>();
        ProjectWindowUseCase = provider.GetRequiredService<ProjectWindowUseCase>();
        MenuItemUseCase = provider.GetRequiredService<MenuItemUseCase>();
        MovieRecordingUseCase = provider.GetRequiredService<MovieRecordingUseCase>();
        ProfilerUseCase = provider.GetRequiredService<ProfilerUseCase>();
        SceneViewUseCase = provider.GetRequiredService<SceneViewUseCase>();
        GameViewUseCase = provider.GetRequiredService<GameViewUseCase>();

        InputUseCase = provider.GetRequiredService<InputUseCase>();
        TimelineUseCase = provider.GetRequiredService<TimelineUseCase>();
        ExtensionUseCase = provider.GetRequiredService<ExtensionUseCase>();
        CSharpUseCase = provider.GetRequiredService<CSharpUseCase>();
        BaseUrl = baseUrl;
    }

    /// <summary>
    /// Deletes an asset file and its .meta from disk using UNICORTEX_PROJECT_PATH.
    /// </summary>
    public static void DeleteAssetFile(string assetPath)
    {
        var projectPath = Environment.GetEnvironmentVariable("UNICORTEX_PROJECT_PATH");
        if (projectPath is null)
        {
            return;
        }

        var fullPath = Path.Combine(projectPath, assetPath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        var metaPath = fullPath + ".meta";
        if (File.Exists(metaPath))
        {
            File.Delete(metaPath);
        }
    }

    /// <summary>
    /// Reads the text of an asset file from disk using UNICORTEX_PROJECT_PATH, or returns null if it does not exist.
    /// </summary>
    public static string? ReadAssetText(string assetPath)
    {
        var projectPath = Environment.GetEnvironmentVariable("UNICORTEX_PROJECT_PATH")
                          ?? throw new InvalidOperationException("UNICORTEX_PROJECT_PATH is not set.");
        var fullPath = Path.Combine(projectPath, assetPath);
        return File.Exists(fullPath) ? File.ReadAllText(fullPath) : null;
    }

    /// <summary>
    /// Reads the GUID of an asset from its .meta file using UNICORTEX_PROJECT_PATH.
    /// </summary>
    public static string ReadAssetGuid(string assetPath)
    {
        var projectPath = Environment.GetEnvironmentVariable("UNICORTEX_PROJECT_PATH")
                          ?? throw new InvalidOperationException("UNICORTEX_PROJECT_PATH is not set.");
        const string prefix = "guid: ";
        var guidLine = File.ReadLines(Path.Combine(projectPath, assetPath + ".meta"))
            .First(line => line.StartsWith(prefix, StringComparison.Ordinal));
        return guidLine.Substring(prefix.Length).Trim();
    }

    public static async ValueTask<UnityEditorFixture> CreateAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Information));
        services.AddUniCortexCore();

        var provider = services.BuildServiceProvider();
        var urlProvider = provider.GetRequiredService<IUnityServerUrlProvider>();
        var baseUrl = urlProvider.GetUrl();

        // Connection check using the retry-capable HttpClient.
        // HttpRequestHandler automatically retries during domain reloads.
        // After the initial connection succeeds, wait briefly for the server to
        // fully stabilize (e.g., after a run_tests cycle that may leave the
        // Editor temporarily busy).
        var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
        var checkClient = httpClientFactory.CreateClient(HttpClientNames.UniCortex);
        using var pingResponse = await checkClient.GetAsync($"{baseUrl}{ApiRoutes.Ping}");
        pingResponse.EnsureSuccessStatusCode();
        await Task.Delay(3000);

        var fixture = new UnityEditorFixture(provider, baseUrl);
        // Start every test class in edit mode, so that play mode left by an earlier class does not fail this one.
        await fixture.EnsureEditModeAsync();
        return fixture;
    }

    /// <summary>
    /// Brings the Editor back to edit mode and returns once it has settled there: it leaves play mode when the Editor
    /// is in it, and waits while the Editor is still changing play mode (isPlayingOrWillChangePlaymode). A test that
    /// was cancelled while the Editor was slow to enter play mode once left it in play mode after its own clean-up,
    /// and the tests after it failed. Throws after five minutes.
    /// </summary>
    public async ValueTask EnsureEditModeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var ct = timeout.Token;
        while (true)
        {
            var status = await EditorUseCase.GetStatusAsync(ct);
            if (status.isPlaying)
            {
                await EditorUseCase.UnpauseAsync(ct);
                await EditorUseCase.ExitPlayModeAsync(ct);
                continue;
            }

            if (!status.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
        }
    }
}
