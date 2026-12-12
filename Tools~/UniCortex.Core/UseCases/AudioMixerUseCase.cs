using System.Globalization;
using System.Text.Json;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.UseCases;

/// <summary>
/// Creates and edits AudioMixer assets (groups, effects, parameter values, exposed parameters and snapshots) and
/// routes AudioSources to their groups.
/// </summary>
public class AudioMixerUseCase(IUnityEditorClient client)
{
    /// <summary>
    /// Creates an AudioMixer asset with a Master group and one snapshot. Returns the response as JSON.
    /// </summary>
    public async ValueTask<string> CreateAsync(string assetPath, CancellationToken cancellationToken = default)
    {
        var request = new CreateAudioMixerRequest { assetPath = assetPath };
        var response = await client.PostAsync<CreateAudioMixerRequest, CreateAudioMixerResponse>(
            ApiRoutes.AudioMixerCreate, request, cancellationToken);
        return JsonSerializer.Serialize(response, JsonOptions.Default);
    }

    /// <summary>
    /// Returns the groups (with their volume, pitch and effects per snapshot), the snapshots and the exposed
    /// parameters of an AudioMixer as JSON.
    /// </summary>
    public async ValueTask<string> GetAsync(string assetPath, CancellationToken cancellationToken = default)
    {
        var request = new GetAudioMixerRequest { assetPath = assetPath };
        var response = await client.GetAsync<GetAudioMixerRequest, GetAudioMixerResponse>(
            ApiRoutes.AudioMixer, request, cancellationToken);
        return JsonSerializer.Serialize(response, JsonOptions.Default);
    }

    /// <summary>
    /// Adds a child group under parentGroup (the master group when it is empty).
    /// </summary>
    public async ValueTask<string> AddGroupAsync(string assetPath, string groupName, string? parentGroup,
        CancellationToken cancellationToken = default)
    {
        var request = new AddAudioMixerGroupRequest
        {
            assetPath = assetPath,
            groupName = groupName,
            parentGroup = parentGroup ?? string.Empty
        };
        var response = await client.PostAsync<AddAudioMixerGroupRequest, AddAudioMixerGroupResponse>(
            ApiRoutes.AudioMixerAddGroup, request, cancellationToken);
        return $"Group '{response.path}' added.";
    }

    /// <summary>
    /// Renames a group.
    /// </summary>
    public async ValueTask<string> RenameGroupAsync(string assetPath, string group, string newName,
        CancellationToken cancellationToken = default)
    {
        var request = new RenameAudioMixerGroupRequest { assetPath = assetPath, group = group, newName = newName };
        var response = await client.PostAsync<RenameAudioMixerGroupRequest, RenameAudioMixerGroupResponse>(
            ApiRoutes.AudioMixerRenameGroup, request, cancellationToken);
        return $"Group '{group}' renamed to '{response.path}'.";
    }

    /// <summary>
    /// Removes a group with its child groups.
    /// </summary>
    public async ValueTask<string> RemoveGroupAsync(string assetPath, string group,
        CancellationToken cancellationToken = default)
    {
        var request = new RemoveAudioMixerGroupRequest { assetPath = assetPath, group = group };
        var response = await client.PostAsync<RemoveAudioMixerGroupRequest, RemoveAudioMixerGroupResponse>(
            ApiRoutes.AudioMixerRemoveGroup, request, cancellationToken);
        return $"Removed groups: {string.Join(", ", response.removedPaths)}.";
    }

    /// <summary>
    /// Adds an effect to a group at index (the end when it is -1). A Send effect sends to sendTargetGroup.
    /// </summary>
    public async ValueTask<string> AddEffectAsync(string assetPath, string group, string effect, int index = -1,
        string? sendTargetGroup = null, int sendTargetEffectIndex = -1, CancellationToken cancellationToken = default)
    {
        var request = new AddAudioMixerEffectRequest
        {
            assetPath = assetPath,
            group = group,
            effect = effect,
            index = index,
            sendTargetGroup = sendTargetGroup ?? string.Empty,
            sendTargetEffectIndex = sendTargetEffectIndex
        };
        var response = await client.PostAsync<AddAudioMixerEffectRequest, AddAudioMixerEffectResponse>(
            ApiRoutes.AudioMixerAddEffect, request, cancellationToken);
        return $"{effect} added to group '{group}' at effect index {response.effectIndex}.";
    }

    /// <summary>
    /// Removes the effect at effectIndex from a group.
    /// </summary>
    public async ValueTask<string> RemoveEffectAsync(string assetPath, string group, int effectIndex,
        CancellationToken cancellationToken = default)
    {
        var request = new RemoveAudioMixerEffectRequest
        {
            assetPath = assetPath,
            group = group,
            effectIndex = effectIndex
        };
        var response = await client.PostAsync<RemoveAudioMixerEffectRequest, RemoveAudioMixerEffectResponse>(
            ApiRoutes.AudioMixerRemoveEffect, request, cancellationToken);
        return $"{response.effect} at effect index {effectIndex} removed from group '{group}'.";
    }

    /// <summary>
    /// Sets the value of a group parameter (effectIndex -1) or of an effect parameter in a snapshot
    /// (the start snapshot when it is empty).
    /// </summary>
    public async ValueTask<string> SetParameterValueAsync(string assetPath, string group, string parameter,
        float value, int effectIndex = -1, string? snapshot = null, CancellationToken cancellationToken = default)
    {
        var request = new SetAudioMixerParameterValueRequest
        {
            assetPath = assetPath,
            group = group,
            effectIndex = effectIndex,
            parameter = parameter,
            value = value,
            snapshot = snapshot ?? string.Empty
        };
        var response = await client
            .PostAsync<SetAudioMixerParameterValueRequest, SetAudioMixerParameterValueResponse>(
                ApiRoutes.AudioMixerParameterValue, request, cancellationToken);
        return $"{DescribeParameter(group, effectIndex, parameter)} set to " +
               $"{response.value.ToString(CultureInfo.InvariantCulture)} in snapshot '{response.snapshot}'.";
    }

    /// <summary>
    /// Exposes a group parameter (effectIndex -1) or an effect parameter under exposedName, so that scripts can
    /// change it with AudioMixer.SetFloat.
    /// </summary>
    public async ValueTask<string> ExposeParameterAsync(string assetPath, string group, string parameter,
        string exposedName, int effectIndex = -1, CancellationToken cancellationToken = default)
    {
        var request = new ExposeAudioMixerParameterRequest
        {
            assetPath = assetPath,
            group = group,
            effectIndex = effectIndex,
            parameter = parameter,
            exposedName = exposedName
        };
        await client.PostAsync<ExposeAudioMixerParameterRequest, ExposeAudioMixerParameterResponse>(
            ApiRoutes.AudioMixerExposeParameter, request, cancellationToken);
        return $"{DescribeParameter(group, effectIndex, parameter)} is exposed as '{exposedName}'.";
    }

    /// <summary>
    /// Stops exposing the parameter exposed as exposedName.
    /// </summary>
    public async ValueTask<string> UnexposeParameterAsync(string assetPath, string exposedName,
        CancellationToken cancellationToken = default)
    {
        var request = new UnexposeAudioMixerParameterRequest { assetPath = assetPath, exposedName = exposedName };
        await client.PostAsync<UnexposeAudioMixerParameterRequest, UnexposeAudioMixerParameterResponse>(
            ApiRoutes.AudioMixerUnexposeParameter, request, cancellationToken);
        return $"'{exposedName}' is no longer exposed.";
    }

    /// <summary>
    /// Adds a snapshot copied from copyFrom (the start snapshot when it is empty).
    /// </summary>
    public async ValueTask<string> AddSnapshotAsync(string assetPath, string name, string? copyFrom = null,
        CancellationToken cancellationToken = default)
    {
        var request = new AddAudioMixerSnapshotRequest
        {
            assetPath = assetPath,
            name = name,
            copyFrom = copyFrom ?? string.Empty
        };
        var response = await client.PostAsync<AddAudioMixerSnapshotRequest, AddAudioMixerSnapshotResponse>(
            ApiRoutes.AudioMixerAddSnapshot, request, cancellationToken);
        return $"Snapshot '{name}' added as a copy of '{response.copiedFrom}'.";
    }

    /// <summary>
    /// Removes a snapshot. The last snapshot of a mixer cannot be removed.
    /// </summary>
    public async ValueTask<string> RemoveSnapshotAsync(string assetPath, string snapshot,
        CancellationToken cancellationToken = default)
    {
        var request = new RemoveAudioMixerSnapshotRequest { assetPath = assetPath, snapshot = snapshot };
        var response = await client.PostAsync<RemoveAudioMixerSnapshotRequest, RemoveAudioMixerSnapshotResponse>(
            ApiRoutes.AudioMixerRemoveSnapshot, request, cancellationToken);
        return $"Snapshot '{snapshot}' removed. The start snapshot is '{response.startSnapshot}'.";
    }

    /// <summary>
    /// Routes the AudioSource at componentIndex of a GameObject to a group.
    /// </summary>
    public async ValueTask<string> SetAudioSourceOutputAsync(int instanceId, string assetPath, string group,
        int componentIndex = 0, CancellationToken cancellationToken = default)
    {
        var request = new SetAudioSourceOutputRequest
        {
            instanceId = instanceId,
            componentIndex = componentIndex,
            assetPath = assetPath,
            group = group
        };
        await client.PostAsync<SetAudioSourceOutputRequest, SetAudioSourceOutputResponse>(
            ApiRoutes.AudioSourceSetOutput, request, cancellationToken);
        return $"AudioSource output of GameObject {instanceId} set to group '{group}' of '{assetPath}'.";
    }

    private static string DescribeParameter(string group, int effectIndex, string parameter)
    {
        return effectIndex < 0
            ? $"The {parameter} of group '{group}'"
            : $"The '{parameter}' of the effect at index {effectIndex} of group '{group}'";
    }
}
