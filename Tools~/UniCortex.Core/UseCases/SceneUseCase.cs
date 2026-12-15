using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.UseCases;

public class SceneUseCase(IUnityEditorClient client)
{
    public async ValueTask<string> CreateAsync(string scenePath, CancellationToken cancellationToken)
    {
        var request = new CreateSceneRequest { scenePath = scenePath };
        await client.PostAsync<CreateSceneRequest, CreateSceneResponse>(ApiRoutes.SceneCreate, request, cancellationToken);
        return $"Scene created: {scenePath}";
    }

    public async ValueTask<string> OpenAsync(string scenePath, CancellationToken cancellationToken)
    {
        var request = new OpenSceneRequest { scenePath = scenePath };
        await client.PostAsync<OpenSceneRequest, OpenSceneResponse>(ApiRoutes.SceneOpen, request, cancellationToken);
        return $"Scene opened: {scenePath}";
    }

    public async ValueTask<string> DiscardChangesAsync(CancellationToken cancellationToken)
    {
        await client.PostAsync<DiscardSceneChangesRequest, DiscardSceneChangesResponse>(
            ApiRoutes.SceneDiscard, cancellationToken: cancellationToken);
        return "Scene changes discarded.";
    }

    public async ValueTask<string> SaveAsAsync(string scenePath, CancellationToken cancellationToken)
    {
        var request = new SaveSceneAsRequest { scenePath = scenePath };
        await client.PostAsync<SaveSceneAsRequest, SaveSceneAsResponse>(ApiRoutes.SceneSaveAs, request,
            cancellationToken);
        return $"Active scene saved as: {scenePath}";
    }

    /// <summary>
    /// Gets the GameObject tree of every loaded scene (or the Prefab in Prefab Mode), or only the subtree of
    /// parentInstanceId, down to depth levels below the top-level GameObjects.
    /// </summary>
    public async ValueTask<string> GetHierarchyAsync(int? parentInstanceId = null, int? depth = null,
        CancellationToken cancellationToken = default)
    {
        var request = new GetHierarchyRequest { parentInstanceId = parentInstanceId, depth = depth };
        var response = await client.GetAsync<GetHierarchyRequest, GetHierarchyResponse>(
            ApiRoutes.Hierarchy, request, cancellationToken);
        return JsonSerializer.Serialize(response, s_hierarchyJsonOptions);
    }

    /// <summary>
    /// Writes childCount only for the GameObjects whose children were left out by depth, and children only for the
    /// GameObjects that have some listed, so that a leaf is its name and instanceId only (most GameObjects of a
    /// large scene are leaves) and a cut tree still shows where more GameObjects are.
    /// </summary>
    private static readonly JsonSerializerOptions s_hierarchyJsonOptions = new(JsonOptions.Default)
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                WriteChildCountOnlyWhenCut,
                typeInfo => JsonOptions.OmitEmpty(typeInfo, typeof(GameObjectNode), nameof(GameObjectNode.children))
            }
        }
    };

    private static void WriteChildCountOnlyWhenCut(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Type != typeof(GameObjectNode))
        {
            return;
        }

        // By index: Properties is an interface (IList<T>), so foreach would allocate an enumerator.
        var properties = typeInfo.Properties;
        for (var i = 0; i < properties.Count; i++)
        {
            var property = properties[i];
            if (property.Name == nameof(GameObjectNode.childCount))
            {
                property.ShouldSerialize = (node, _) =>
                    ((GameObjectNode)node).childCount > ((GameObjectNode)node).children.Count;
            }
        }
    }
}
