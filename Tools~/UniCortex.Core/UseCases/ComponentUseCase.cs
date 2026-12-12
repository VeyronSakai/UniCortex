using System.Text.Json;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.Extensions;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.UseCases;

public class ComponentUseCase(IUnityEditorClient client)
{
    public async ValueTask<string> AddAsync(int instanceId, string componentType, string assemblyName,
        CancellationToken cancellationToken)
    {
        var request = new AddComponentRequest
        {
            instanceId = instanceId, componentType = componentType, assemblyName = assemblyName
        };
        await client.PostAsync<AddComponentRequest, AddComponentResponse>(ApiRoutes.ComponentAdd, request,
            cancellationToken);
        return $"Component '{componentType}' added successfully.";
    }

    public async ValueTask<string> RemoveAsync(int instanceId, string componentType, string assemblyName,
        int componentIndex = 0, CancellationToken cancellationToken = default)
    {
        var request = new RemoveComponentRequest
        {
            instanceId = instanceId,
            componentType = componentType,
            assemblyName = assemblyName,
            componentIndex = componentIndex
        };
        await client.PostAsync<RemoveComponentRequest, RemoveComponentResponse>(ApiRoutes.ComponentRemove, request,
            cancellationToken);
        return $"Component '{componentType}' removed successfully.";
    }

    /// <summary>
    /// Returns the properties of the component as JSON, expanding arrays and nested serializable values down to
    /// depth levels (every level when depth is null). Entries that are not object references have no reference.
    /// </summary>
    public async ValueTask<string> GetPropertiesAsync(int instanceId, string componentType, string assemblyName,
        int componentIndex = 0, int? depth = null, CancellationToken cancellationToken = default)
    {
        var request = new GetComponentPropertiesRequest
        {
            instanceId = instanceId,
            componentType = componentType,
            assemblyName = assemblyName,
            componentIndex = componentIndex,
            // A null depth is left out of the query.
            depth = depth
        };
        var response = await client.GetAsync<GetComponentPropertiesRequest, GetComponentPropertiesResponse>(
            ApiRoutes.ComponentProperties, request, cancellationToken);
        response.properties.OmitEmptyReferences();
        return JsonSerializer.Serialize(response, JsonOptions.Default);
    }

    /// <summary>
    /// Sets the property of the component at componentIndex among the components of the same type on the
    /// GameObject.
    /// </summary>
    public async ValueTask<string> SetPropertyAsync(int instanceId, string componentType, string assemblyName,
        string propertyPath, string value, int componentIndex = 0, CancellationToken cancellationToken = default)
    {
        var request = new SetComponentPropertyRequest
        {
            instanceId = instanceId,
            componentType = componentType,
            assemblyName = assemblyName,
            componentIndex = componentIndex,
            propertyPath = propertyPath,
            value = value
        };
        await client.PostAsync<SetComponentPropertyRequest, SetComponentPropertyResponse>(
            ApiRoutes.ComponentSetProperty, request, cancellationToken);
        return $"Property '{propertyPath}' set to '{value}' successfully.";
    }
}
