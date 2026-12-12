using ConsoleAppFramework;
using UniCortex.Core.UseCases;

namespace UniCortex.Cli.Commands;

public class SceneCommands(SceneUseCase sceneUseCase)
{
    /// <summary>Create a new empty scene and save it at the specified asset path. Fails while a loaded scene or the Prefab in Prefab Mode has unsaved changes.</summary>
    /// <param name="scenePath">Asset path to save the scene (e.g. "Assets/Scenes/NewScene.unity").</param>
    [Command("create")]
    public async Task Create([Argument] string scenePath, CancellationToken cancellationToken)
    {
        var message = await sceneUseCase.CreateAsync(scenePath, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Open a scene in the Unity Editor by its asset path. Fails while a loaded scene or the Prefab in Prefab Mode has unsaved changes.</summary>
    /// <param name="scenePath">Asset path of the scene to open (e.g. "Assets/Scenes/Main.unity").</param>
    [Command("open")]
    public async Task Open([Argument] string scenePath, CancellationToken cancellationToken)
    {
        var message = await sceneUseCase.OpenAsync(scenePath, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Discard the unsaved changes of every loaded scene by reloading it from disk. Fails while an untitled scene has unsaved changes.</summary>
    [Command("discard")]
    public async Task Discard(CancellationToken cancellationToken)
    {
        var message = await sceneUseCase.DiscardChangesAsync(cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Save the active scene to the specified asset path without the save panel, like File > Save As. Fails if the path already exists.</summary>
    /// <param name="scenePath">Asset path to save the scene to (e.g. "Assets/Scenes/NewScene.unity").</param>
    [Command("save-as")]
    public async Task SaveAs([Argument] string scenePath, CancellationToken cancellationToken)
    {
        var message = await sceneUseCase.SaveAsAsync(scenePath, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Get the GameObject hierarchy of every loaded scene (or the Prefab in Prefab Mode).</summary>
    /// <param name="parentInstanceId">Print only the subtree of this GameObject.</param>
    /// <param name="depth">Levels to list below the scene roots (or the parent); 0 lists them only. GameObjects whose children are left out have childCount.</param>
    [Command("hierarchy")]
    public async Task Hierarchy(int? parentInstanceId = null, int? depth = null,
        CancellationToken cancellationToken = default)
    {
        var json = await sceneUseCase.GetHierarchyAsync(parentInstanceId, depth, cancellationToken);
        Console.WriteLine(json);
    }
}
