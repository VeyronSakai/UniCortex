using System.ComponentModel;
using JetBrains.Annotations;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.UseCases;

namespace UniCortex.Mcp.Tools;

[McpServerToolType, UsedImplicitly]
public class AudioMixerTools(AudioMixerUseCase audioMixerUseCase, IAsyncOperationSequencer sequencer)
{
    private const string AssetPathDescription =
        "The asset path of the AudioMixer (e.g. \"Assets/Audio/Main.mixer\").";

    private const string GroupDescription =
        "The mixer group: a path from the master group (e.g. \"Master/Music\") or a group name (e.g. \"Music\"). " +
        "Use the path when several groups share the name. Use get_audio_mixer to list groups.";

    private const string EffectIndexDescription =
        "The index of the effect in the group's effect list, as get_audio_mixer lists it " +
        "(the group's Attenuation effect counts too).";

    private const string ParameterDescription =
        "The parameter. For a group (effectIndex -1): \"volume\" (dB) or \"pitch\" (1 = normal speed). " +
        "For an effect: a parameter name that get_audio_mixer lists for it (e.g. \"Cutoff freq\"), or \"mix\" " +
        "for the send level of a Send effect (or the wet mix level of an effect with wet mixing on).";

    [McpServerTool(Name = "create_audio_mixer", ReadOnly = false),
     Description("Create a new AudioMixer asset (.mixer) with a \"Master\" group and one snapshot, " +
                 "the same as Assets > Create > Audio Mixer."),
     UsedImplicitly]
    public ValueTask<CallToolResult> CreateAudioMixerAsync(
        [Description("Asset path where the AudioMixer will be saved. Must end with \".mixer\" " +
                     "(e.g. \"Assets/Audio/Main.mixer\"). Missing folders are created.")]
        string assetPath,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.CreateAsync(assetPath, ct), cancellationToken);

    [McpServerTool(Name = "get_audio_mixer", ReadOnly = true),
     Description("Get the groups, snapshots and exposed parameters of an AudioMixer. Each group has its path " +
                 "(e.g. \"Master/Music\"), its volume (dB) and pitch per snapshot, and its effects in order, each " +
                 "with its index, its parameters (value per snapshot, range, units, and the display scale the " +
                 "Audio Mixer window multiplies values by, e.g. 1000 for ms) and, for a Send, the group and " +
                 "effect index it sends to. Values follow the order of snapshots. Each exposed parameter lists its " +
                 "name, group path, effect index (-1 for a group parameter) and parameter."),
     UsedImplicitly]
    public ValueTask<CallToolResult> GetAudioMixerAsync(
        [Description(AssetPathDescription)] string assetPath,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.GetAsync(assetPath, ct), cancellationToken);

    [McpServerTool(Name = "add_audio_mixer_group", ReadOnly = false),
     Description("Add a child group to an AudioMixer (e.g. \"Music\" or \"Effect\" under Master). Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> AddAudioMixerGroupAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description("Name of the new group. Must not contain '/' and must be unique among its siblings.")]
        string groupName,
        [Description("The parent group: a path from the master group (e.g. \"Master/Music\") or a group name. " +
                     "Default: the master group.")]
        string? parentGroup = null,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.AddGroupAsync(assetPath, groupName, parentGroup, ct), cancellationToken);

    [McpServerTool(Name = "rename_audio_mixer_group", ReadOnly = false),
     Description("Rename a group of an AudioMixer. The master group can be renamed too. Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> RenameAudioMixerGroupAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description(GroupDescription)] string group,
        [Description("The new name. Must not contain '/' and must be unique among its siblings.")]
        string newName,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.RenameGroupAsync(assetPath, group, newName, ct), cancellationToken);

    [McpServerTool(Name = "remove_audio_mixer_group", ReadOnly = false),
     Description("Remove a group of an AudioMixer together with its child groups, the same as Delete in the " +
                 "Audio Mixer window: Send effects that send to the removed groups lose their target and stop " +
                 "exposing their send levels, and the parameters of the removed groups stop being exposed. " +
                 "The master group cannot be removed. " +
                 "Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> RemoveAudioMixerGroupAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description(GroupDescription)] string group,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.RemoveGroupAsync(assetPath, group, ct), cancellationToken);

    [McpServerTool(Name = "add_audio_mixer_effect", ReadOnly = false),
     Description("Add an effect to a group of an AudioMixer, the same as Add Effect in the Audio Mixer window. " +
                 "Built-in effects: Lowpass, Highpass, Lowpass Simple, Highpass Simple, Echo, Flange, Chorus, " +
                 "Distortion, Normalize, ParamEQ, Pitch Shifter, Compressor, SFX Reverb, Send, Receive, Duck Volume " +
                 "(an unknown name gets an error that lists the effects available, audio plugins included). " +
                 "A Send sends to a Receive or Duck Volume effect of another group (sendTargetGroup); its send " +
                 "level (\"mix\") starts at -80 dB, which is silent, so raise it with " +
                 "set_audio_mixer_parameter_value. A Send that would make a feedback loop is rejected. " +
                 "Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> AddAudioMixerEffectAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description(GroupDescription)] string group,
        [Description("The effect name (e.g. \"Lowpass\", \"SFX Reverb\", \"Send\"). Case-insensitive.")]
        string effect,
        [Description("Where to insert the effect in the group's effect list (0 = first). Effects before the " +
                     "Attenuation effect are applied before the group's volume. Default: -1, the end.")]
        int index = -1,
        [Description("For a Send effect only: the group to send to (path or name). It needs a Receive or " +
                     "Duck Volume effect. Default: no target.")]
        string? sendTargetGroup = null,
        [Description("For a Send effect only: the index of the Receive or Duck Volume effect in sendTargetGroup. " +
                     "Default: -1, the only such effect of that group.")]
        int sendTargetEffectIndex = -1,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.AddEffectAsync(assetPath, group, effect, index, sendTargetGroup,
                sendTargetEffectIndex, ct),
            cancellationToken);

    [McpServerTool(Name = "remove_audio_mixer_effect", ReadOnly = false),
     Description("Remove an effect from a group of an AudioMixer, the same as Remove in the Audio Mixer window. " +
                 "Its exposed parameters stop being exposed. Removing a Receive or Duck Volume effect also clears " +
                 "the target of the Send effects that send to it, and their exposed send levels. The Attenuation " +
                 "effect cannot be removed. Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> RemoveAudioMixerEffectAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description(GroupDescription)] string group,
        [Description(EffectIndexDescription)] int effectIndex,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.RemoveEffectAsync(assetPath, group, effectIndex, ct), cancellationToken);

    [McpServerTool(Name = "set_audio_mixer_parameter_value", ReadOnly = false),
     Description("Set the value of a group's volume or pitch, or of an effect parameter, in one snapshot of an " +
                 "AudioMixer. Values are in the units get_audio_mixer lists, before its display scale " +
                 "(e.g. 0.5 for 500 ms), the same values AudioMixer.SetFloat takes. Values out of the range are " +
                 "rejected. Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> SetAudioMixerParameterValueAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description(GroupDescription)] string group,
        [Description(ParameterDescription)] string parameter,
        [Description("The value (e.g. -6 for a volume of -6 dB).")]
        float value,
        [Description(EffectIndexDescription + " Default: -1, a parameter of the group itself.")]
        int effectIndex = -1,
        [Description("The snapshot to set the value in. Default: the start snapshot.")]
        string? snapshot = null,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.SetParameterValueAsync(assetPath, group, parameter, value, effectIndex,
                snapshot, ct),
            cancellationToken);

    [McpServerTool(Name = "expose_audio_mixer_parameter", ReadOnly = false),
     Description("Expose a group's volume or pitch, or an effect parameter, with the given name, so runtime " +
                 "code can call AudioMixer.SetFloat / GetFloat with it. If the parameter is already exposed, " +
                 "it is renamed. Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> ExposeAudioMixerParameterAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description(GroupDescription)] string group,
        [Description(ParameterDescription)] string parameter,
        [Description("Name of the exposed parameter (e.g. \"MusicVolume\"). Must be unique in the mixer.")]
        string exposedName,
        [Description(EffectIndexDescription + " Default: -1, a parameter of the group itself.")]
        int effectIndex = -1,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.ExposeParameterAsync(assetPath, group, parameter, exposedName, effectIndex,
                ct),
            cancellationToken);

    [McpServerTool(Name = "unexpose_audio_mixer_parameter", ReadOnly = false),
     Description("Stop exposing an exposed parameter of an AudioMixer. The parameter keeps its value. " +
                 "Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> UnexposeAudioMixerParameterAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description("The name the parameter is exposed as (e.g. \"MusicVolume\").")]
        string exposedName,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.UnexposeParameterAsync(assetPath, exposedName, ct), cancellationToken);

    [McpServerTool(Name = "add_audio_mixer_snapshot", ReadOnly = false),
     Description("Add a snapshot to an AudioMixer, copying the values of another snapshot. Runtime code switches " +
                 "to it with AudioMixerSnapshot.TransitionTo. Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> AddAudioMixerSnapshotAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description("Name of the new snapshot (e.g. \"Paused\"). Must be unique in the mixer.")]
        string name,
        [Description("The snapshot to copy the values from. Default: the start snapshot.")]
        string? copyFrom = null,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.AddSnapshotAsync(assetPath, name, copyFrom, ct), cancellationToken);

    [McpServerTool(Name = "remove_audio_mixer_snapshot", ReadOnly = false),
     Description("Remove a snapshot from an AudioMixer. The last snapshot cannot be removed. Removing the start " +
                 "snapshot makes the first remaining snapshot the start snapshot. Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> RemoveAudioMixerSnapshotAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description("The name of the snapshot to remove.")]
        string snapshot,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.RemoveSnapshotAsync(assetPath, snapshot, ct), cancellationToken);

    [McpServerTool(Name = "set_audio_source_output", ReadOnly = false),
     Description("Route an AudioSource (in a scene or in Prefab Mode) to an AudioMixer group by setting its " +
                 "Output (outputAudioMixerGroup). Supports Undo."),
     UsedImplicitly]
    public ValueTask<CallToolResult> SetAudioSourceOutputAsync(
        [Description("The instance ID of the GameObject that has the AudioSource.")]
        int instanceId,
        [Description(AssetPathDescription)] string assetPath,
        [Description(GroupDescription)] string group,
        [Description("Index of the AudioSource when the GameObject has several. Default: 0.")]
        int componentIndex = 0,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => audioMixerUseCase.SetAudioSourceOutputAsync(instanceId, assetPath, group, componentIndex, ct),
            cancellationToken);
}
