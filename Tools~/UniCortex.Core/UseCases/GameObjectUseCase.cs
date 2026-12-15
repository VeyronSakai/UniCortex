using System.Text.Json;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.UseCases;

public class GameObjectUseCase(IUnityEditorClient client)
{
    /// <summary>
    /// A search without components (includeComponents false) is asked for to keep a long list small, so the empty
    /// components of every match are left out too.
    /// </summary>
    private static readonly JsonSerializerOptions s_findJsonOptions =
        JsonOptions.CreateOmittingEmpty<GameObjectSearchResult>(nameof(GameObjectSearchResult.components));

    /// <summary>
    /// Finds GameObjects with the Hierarchy search syntax, optionally only among the descendants of a parent, and
    /// returns at most maxResults matches with the number of every match.
    /// </summary>
    public async ValueTask<string> FindAsync(string query, int? parentInstanceId = null, int? maxResults = null,
        bool? includeComponents = null, CancellationToken cancellationToken = default)
    {
        var request = new FindGameObjectsRequest
        {
            query = query,
            parentInstanceId = parentInstanceId,
            maxResults = maxResults,
            includeComponents = includeComponents
        };
        var response = await client.GetAsync<FindGameObjectsRequest, FindGameObjectsResponse>(
            ApiRoutes.GameObjects, request, cancellationToken);
        return JsonSerializer.Serialize(response, s_findJsonOptions);
    }

    public async ValueTask<string> CreateAsync(string name, int? parentInstanceId = null, int? siblingIndex = null,
        bool? useRectTransform = null, CancellationToken cancellationToken = default)
    {
        var request = new CreateGameObjectRequest
        {
            name = name,
            parentInstanceId = parentInstanceId,
            siblingIndex = siblingIndex,
            useRectTransform = useRectTransform
        };
        var response = await client.PostAsync<CreateGameObjectRequest, CreateGameObjectResponse>(
            ApiRoutes.GameObjectCreate, request, cancellationToken);
        return JsonSerializer.Serialize(response, JsonOptions.Default);
    }

    public async ValueTask<string> DeleteAsync(int instanceId, CancellationToken cancellationToken)
    {
        var request = new DeleteGameObjectRequest { instanceId = instanceId };
        await client.PostAsync<DeleteGameObjectRequest, DeleteGameObjectResponse>(ApiRoutes.GameObjectDelete, request,
            cancellationToken);
        return $"GameObject {instanceId} deleted.";
    }

    public async ValueTask<string> ModifyAsync(int instanceId, string? name = null, bool? activeSelf = null,
        string? tag = null, int? layer = null, int? parentInstanceId = null, int? siblingIndex = null,
        bool? worldPositionStays = null, CancellationToken cancellationToken = default)
    {
        var request = new ModifyGameObjectRequest
        {
            instanceId = instanceId,
            name = name,
            activeSelf = activeSelf,
            tag = tag,
            layer = layer,
            parentInstanceId = parentInstanceId,
            siblingIndex = siblingIndex,
            worldPositionStays = worldPositionStays
        };
        await client.PostAsync<ModifyGameObjectRequest, ModifyGameObjectResponse>(ApiRoutes.GameObjectModify, request,
            cancellationToken);
        return "GameObject modified successfully.";
    }

    public async ValueTask<string> DuplicateAsync(int instanceId, string? name, CancellationToken cancellationToken)
    {
        var request = new DuplicateGameObjectRequest { instanceId = instanceId, name = name };
        var response = await client.PostAsync<DuplicateGameObjectRequest, DuplicateGameObjectResponse>(
            ApiRoutes.GameObjectDuplicate, request, cancellationToken);
        return JsonSerializer.Serialize(response, JsonOptions.Default);
    }
}
