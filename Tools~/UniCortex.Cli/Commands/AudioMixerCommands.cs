using ConsoleAppFramework;
using UniCortex.Core.UseCases;

namespace UniCortex.Cli.Commands;

public class AudioMixerCommands(AudioMixerUseCase audioMixerUseCase)
{
    /// <summary>Create a new AudioMixer asset (.mixer) with a Master group and one snapshot.</summary>
    /// <param name="assetPath">Asset path ending with ".mixer" (e.g. "Assets/Audio/Main.mixer").</param>
    [Command("create")]
    public async Task Create([Argument] string assetPath, CancellationToken cancellationToken = default)
    {
        var json = await audioMixerUseCase.CreateAsync(assetPath, cancellationToken);
        Console.WriteLine(json);
    }

    /// <summary>Show the groups, snapshots and exposed parameters of an AudioMixer as JSON.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    [Command("get")]
    public async Task Get([Argument] string assetPath, CancellationToken cancellationToken = default)
    {
        var json = await audioMixerUseCase.GetAsync(assetPath, cancellationToken);
        Console.WriteLine(json);
    }
}

public class AudioMixerGroupCommands(AudioMixerUseCase audioMixerUseCase)
{
    /// <summary>Add a child group to an AudioMixer.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="groupName">Name of the new group.</param>
    /// <param name="parent">Parent group path (e.g. "Master/Music") or name. Default: the master group.</param>
    [Command("add")]
    public async Task Add([Argument] string assetPath, [Argument] string groupName, string? parent = null,
        CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.AddGroupAsync(assetPath, groupName, parent, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Rename a group of an AudioMixer.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="group">Group path (e.g. "Master/Music") or name.</param>
    /// <param name="newName">The new name.</param>
    [Command("rename")]
    public async Task Rename([Argument] string assetPath, [Argument] string group, [Argument] string newName,
        CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.RenameGroupAsync(assetPath, group, newName, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Remove a group of an AudioMixer with its child groups.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="group">Group path (e.g. "Master/Music") or name.</param>
    [Command("remove")]
    public async Task Remove([Argument] string assetPath, [Argument] string group,
        CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.RemoveGroupAsync(assetPath, group, cancellationToken);
        Console.WriteLine(message);
    }
}

public class AudioMixerEffectCommands(AudioMixerUseCase audioMixerUseCase)
{
    /// <summary>Add an effect (e.g. "Lowpass", "SFX Reverb", "Send") to a group of an AudioMixer.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="group">Group path (e.g. "Master/Music") or name.</param>
    /// <param name="effect">The effect name. Case-insensitive.</param>
    /// <param name="index">Where to insert it in the group's effect list (0 = first). Default: the end.</param>
    /// <param name="sendTargetGroup">For a Send: the group with the Receive or Duck Volume effect to send to.</param>
    /// <param name="sendTargetEffectIndex">For a Send: the index of that effect. Default: the only one.</param>
    [Command("add")]
    public async Task Add([Argument] string assetPath, [Argument] string group, [Argument] string effect,
        int index = -1, string? sendTargetGroup = null, int sendTargetEffectIndex = -1,
        CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.AddEffectAsync(assetPath, group, effect, index, sendTargetGroup,
            sendTargetEffectIndex, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Remove an effect from a group of an AudioMixer.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="group">Group path (e.g. "Master/Music") or name.</param>
    /// <param name="effectIndex">Index of the effect, as "audio-mixer get" lists it.</param>
    [Command("remove")]
    public async Task Remove([Argument] string assetPath, [Argument] string group, [Argument] int effectIndex,
        CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.RemoveEffectAsync(assetPath, group, effectIndex, cancellationToken);
        Console.WriteLine(message);
    }
}

public class AudioMixerParameterCommands(AudioMixerUseCase audioMixerUseCase)
{
    /// <summary>Set a group's volume or pitch, or an effect parameter, in a snapshot of an AudioMixer.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="group">Group path (e.g. "Master/Music") or name.</param>
    /// <param name="parameter">"volume", "pitch", an effect parameter name, or "mix" (send / wet mix level).</param>
    /// <param name="value">The value, the same as AudioMixer.SetFloat takes (e.g. -6 for -6 dB).</param>
    /// <param name="effectIndex">Index of the effect. Default: -1, a parameter of the group itself.</param>
    /// <param name="snapshot">The snapshot to set the value in. Default: the start snapshot.</param>
    [Command("set")]
    public async Task Set([Argument] string assetPath, [Argument] string group, [Argument] string parameter,
        [Argument] float value, int effectIndex = -1, string? snapshot = null,
        CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.SetParameterValueAsync(assetPath, group, parameter, value,
            effectIndex, snapshot, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Expose a group's volume or pitch, or an effect parameter, under the given name.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="group">Group path (e.g. "Master/Music") or name.</param>
    /// <param name="parameter">"volume", "pitch", an effect parameter name, or "mix" (send / wet mix level).</param>
    /// <param name="exposedName">Name of the exposed parameter (e.g. "MusicVolume"). Renames it if exposed.</param>
    /// <param name="effectIndex">Index of the effect. Default: -1, a parameter of the group itself.</param>
    [Command("expose")]
    public async Task Expose([Argument] string assetPath, [Argument] string group, [Argument] string parameter,
        [Argument] string exposedName, int effectIndex = -1, CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.ExposeParameterAsync(assetPath, group, parameter, exposedName,
            effectIndex, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Stop exposing an exposed parameter of an AudioMixer.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="exposedName">The name the parameter is exposed as.</param>
    [Command("unexpose")]
    public async Task Unexpose([Argument] string assetPath, [Argument] string exposedName,
        CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.UnexposeParameterAsync(assetPath, exposedName, cancellationToken);
        Console.WriteLine(message);
    }
}

public class AudioMixerSnapshotCommands(AudioMixerUseCase audioMixerUseCase)
{
    /// <summary>Add a snapshot to an AudioMixer, copying the values of another snapshot.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="name">Name of the new snapshot.</param>
    /// <param name="copyFrom">The snapshot to copy the values from. Default: the start snapshot.</param>
    [Command("add")]
    public async Task Add([Argument] string assetPath, [Argument] string name, string? copyFrom = null,
        CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.AddSnapshotAsync(assetPath, name, copyFrom, cancellationToken);
        Console.WriteLine(message);
    }

    /// <summary>Remove a snapshot from an AudioMixer. The last snapshot cannot be removed.</summary>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="snapshot">The name of the snapshot.</param>
    [Command("remove")]
    public async Task Remove([Argument] string assetPath, [Argument] string snapshot,
        CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.RemoveSnapshotAsync(assetPath, snapshot, cancellationToken);
        Console.WriteLine(message);
    }
}

public class AudioSourceCommands(AudioMixerUseCase audioMixerUseCase)
{
    /// <summary>Route an AudioSource to an AudioMixer group.</summary>
    /// <param name="instanceId">Instance ID of the GameObject that has the AudioSource.</param>
    /// <param name="assetPath">Asset path of the AudioMixer.</param>
    /// <param name="group">Group path (e.g. "Master/Music") or name.</param>
    /// <param name="componentIndex">Index of the AudioSource when the GameObject has several.</param>
    [Command("set-output")]
    public async Task SetOutput([Argument] int instanceId, [Argument] string assetPath, [Argument] string group,
        int componentIndex = 0, CancellationToken cancellationToken = default)
    {
        var message = await audioMixerUseCase.SetAudioSourceOutputAsync(instanceId, assetPath, group,
            componentIndex, cancellationToken);
        Console.WriteLine(message);
    }
}
