using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Edits AudioMixer assets through the internal members the Audio Mixer window uses
    /// (see <see cref="AudioMixerControllerReflection"/>). Every edit records Undo and saves the asset.
    /// </summary>
    internal sealed class AudioMixerOperationsAdapter : IAudioMixerOperations
    {
        private const string MixerExtension = ".mixer";
        private const char GroupPathSeparator = '/';
        private const string AttenuationEffect = "Attenuation";
        private const string SendEffect = "Send";
        private const string ReceiveEffect = "Receive";
        private const string DuckVolumeEffect = "Duck Volume";

        /// <summary>
        /// The range of the pitch slider in the Audio Mixer window (private constants of AudioMixerEffectView).
        /// </summary>
        private const float MinPitch = 0.01f;
        private const float MaxPitch = 10f;

        /// <inheritdoc />
        public CreateAudioMixerResponse Create(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath) ||
                !assetPath.EndsWith(MixerExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"assetPath must end with '{MixerExtension}' (got '{assetPath}').");
            }

            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
            {
                throw new ArgumentException($"An asset already exists at '{assetPath}'.");
            }

            AssetUtility.EnsureParentFolderExists(assetPath);
            AudioMixerControllerReflection.CreateMixerAt(assetPath);
            AssetDatabase.SaveAssets();

            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(assetPath) == null)
            {
                throw new ArgumentException($"Failed to create AudioMixer at '{assetPath}'.");
            }

            return new CreateAudioMixerResponse(true, assetPath);
        }

        /// <inheritdoc />
        public GetAudioMixerResponse Get(string assetPath)
        {
            var mixer = LoadMixer(assetPath);
            var groups = CollectGroups(mixer);
            var snapshots = AudioMixerControllerReflection.GetSnapshots(mixer);

            var groupEntries = new List<AudioMixerGroupEntry>(groups.Count);
            for (var i = 0; i < groups.Count; i++)
            {
                groupEntries.Add(DescribeGroup(mixer, groups[i], groups, snapshots));
            }

            var startSnapshot = AudioMixerControllerReflection.GetStartSnapshot(mixer);
            var snapshotEntries = new List<AudioMixerSnapshotEntry>(snapshots.Length);
            for (var i = 0; i < snapshots.Length; i++)
            {
                snapshotEntries.Add(new AudioMixerSnapshotEntry(snapshots[i].name, snapshots[i] == startSnapshot));
            }

            var parameters = AudioMixerControllerReflection.GetExposedParameters(mixer);
            var parameterEntries = new List<AudioMixerExposedParameterEntry>(parameters.Count);
            for (var i = 0; i < parameters.Count; i++)
            {
                parameterEntries.Add(DescribeExposedParameter(parameters[i], groups));
            }

            return new GetAudioMixerResponse(groupEntries, snapshotEntries, parameterEntries);
        }

        /// <inheritdoc />
        public AddAudioMixerGroupResponse AddGroup(string assetPath, string groupName, string parentGroup)
        {
            ValidateGroupName(groupName, "groupName",
                "Use parentGroup to choose where the group is added.");

            var mixer = LoadMixer(assetPath);
            var parent = string.IsNullOrEmpty(parentGroup)
                ? CollectGroups(mixer)[0]
                : ResolveGroup(mixer, parentGroup, assetPath);
            var parentPath = parent.Path;

            // Keep paths unique so that groups can be found again by path.
            if (AudioMixerControllerReflection.GetChildren(parent.Group).Any(c => c.name == groupName))
            {
                throw new ArgumentException($"Group '{parentPath}' already has a child group named '{groupName}'.");
            }

            Undo.RecordObjects(new Object[] { mixer, parent.Group }, "Add Audio Mixer Group");
            AudioMixerControllerReflection.AddGroup(mixer, groupName, parent.Group);
            Save(mixer);

            return new AddAudioMixerGroupResponse(true, parentPath + GroupPathSeparator + groupName);
        }

        /// <inheritdoc />
        public string RenameGroup(string assetPath, string group, string newName)
        {
            ValidateGroupName(newName, "newName", "A group cannot be moved by renaming it.");

            var mixer = LoadMixer(assetPath);
            var target = ResolveGroup(mixer, group, assetPath);

            // Keep paths unique so that groups can be found again by path. The master group has no siblings.
            if (target.Parent != null &&
                AudioMixerControllerReflection.GetChildren(target.Parent)
                    .Any(c => c != target.Group && c.name == newName))
            {
                throw new ArgumentException(
                    $"Group '{target.ParentPath}' already has a child group named '{newName}'.");
            }

            Undo.RecordObject(target.Group, "Rename Audio Mixer Group");
            target.Group.name = newName;
            Save(mixer, target.Group);

            return target.Parent == null ? newName : target.ParentPath + GroupPathSeparator + newName;
        }

        /// <inheritdoc />
        public string[] RemoveGroup(string assetPath, string group)
        {
            var mixer = LoadMixer(assetPath);
            var groups = CollectGroups(mixer);
            var target = ResolveGroup(mixer, group, assetPath);
            if (target.Parent == null)
            {
                throw new ArgumentException("The master group cannot be removed.");
            }

            var descendantPrefix = target.Path + GroupPathSeparator;
            var removedPaths = groups
                .Where(g => g.Path == target.Path || g.Path.StartsWith(descendantPrefix, StringComparison.Ordinal))
                .Select(g => g.Path)
                .ToArray();

            AudioMixerControllerReflection.DeleteGroup(mixer, target.Group);
            Save(mixer);

            return removedPaths;
        }

        /// <inheritdoc />
        public int AddEffect(string assetPath, string group, string effect, int index, string sendTargetGroup,
            int sendTargetEffectIndex)
        {
            var effectName = ResolveEffectType(effect);
            var connect = !string.IsNullOrEmpty(sendTargetGroup);
            if (connect && effectName != SendEffect)
            {
                throw new ArgumentException(
                    $"sendTargetGroup can only be given for a {SendEffect} effect (got '{effectName}').");
            }

            var mixer = LoadMixer(assetPath);
            var target = ResolveGroup(mixer, group, assetPath);
            var effectCount = AudioMixerControllerReflection.GetEffects(target.Group).Length;
            if (index < -1 || index > effectCount)
            {
                throw new ArgumentException(
                    $"index must be between 0 and {effectCount}, or -1 to add the effect at the end (got {index}).");
            }

            var insertIndex = index == -1 ? effectCount : index;
            GroupWithPath sendGroup = default;
            Object sendTarget = null;
            if (connect)
            {
                sendGroup = ResolveGroup(mixer, sendTargetGroup, assetPath);
                sendTarget = ResolveSendTarget(sendGroup, sendTargetEffectIndex);
            }

            // Group the changes so that a single Undo reverts them, and so that they can be reverted on failure.
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.RecordObject(target.Group, "Add Audio Mixer Effect");
            var added = AudioMixerControllerReflection.InsertEffect(mixer, target.Group, effectName, insertIndex);
            Undo.RegisterCreatedObjectUndo(added, "Add Audio Mixer Effect");

            if (sendTarget != null)
            {
                // Unity checks the routing with the Send in place, so it is checked after inserting it.
                if (AudioMixerControllerReflection.WillSendCauseFeedback(mixer, target.Group, insertIndex, sendTarget))
                {
                    Undo.RevertAllDownToGroup(undoGroup);
                    throw new ArgumentException(
                        $"Sending from '{target.Path}' to the {AudioMixerControllerReflection.GetEffectName(sendTarget)} " +
                        $"effect of '{sendGroup.Path}' would make a feedback loop.");
                }

                AudioMixerControllerReflection.SetSendTarget(added, sendTarget);
            }

            Undo.SetCurrentGroupName("Add Audio Mixer Effect");
            Undo.CollapseUndoOperations(undoGroup);
            Save(mixer, target.Group, added);

            return insertIndex;
        }

        /// <inheritdoc />
        public string RemoveEffect(string assetPath, string group, int effectIndex)
        {
            var mixer = LoadMixer(assetPath);
            var target = ResolveGroup(mixer, group, assetPath);
            var effect = GetEffect(target, effectIndex);
            var effectName = AudioMixerControllerReflection.GetEffectName(effect);
            if (effectName == AttenuationEffect)
            {
                throw new ArgumentException(
                    $"The {AttenuationEffect} effect cannot be removed: it applies the volume of the group.");
            }

            AudioMixerControllerReflection.RemoveEffect(mixer, effect, target.Group);
            Save(mixer, target.Group);

            return effectName;
        }

        /// <inheritdoc />
        public SetAudioMixerParameterValueResponse SetParameterValue(string assetPath, string group, int effectIndex,
            string parameter, float value, string snapshot)
        {
            var mixer = LoadMixer(assetPath);
            var target = ResolveGroup(mixer, group, assetPath);
            var resolved = ResolveParameter(target, effectIndex, parameter);
            var snapshotObject = ResolveSnapshot(mixer, snapshot, assetPath);

            if (float.IsNaN(value) || value < resolved.Min || value > resolved.Max)
            {
                throw new ArgumentException(
                    $"{resolved.Description} must be between {Format(resolved.Min)} and {Format(resolved.Max)} " +
                    $"(got {Format(value)}).");
            }

            Undo.RecordObject(snapshotObject, "Set Audio Mixer Parameter Value");
            SetValue(mixer, target.Group, resolved, snapshotObject, value);
            Save(mixer, snapshotObject);

            // The value is not read back: the first value set for an effect added in the same Editor frame reads
            // back as the default until the next frame, although the snapshot stores the new value.
            return new SetAudioMixerParameterValueResponse(true, snapshotObject.name, value);
        }

        /// <inheritdoc />
        public void ExposeParameter(string assetPath, string group, int effectIndex, string parameter,
            string exposedName)
        {
            if (string.IsNullOrWhiteSpace(exposedName))
            {
                throw new ArgumentException("exposedName must not be empty.");
            }

            var mixer = LoadMixer(assetPath);
            var target = ResolveGroup(mixer, group, assetPath);
            var resolved = ResolveParameter(target, effectIndex, parameter);
            var parameterGuid = resolved.Guid;

            var parameters = AudioMixerControllerReflection.GetExposedParameters(mixer);
            if (parameters.Any(p => p.Name == exposedName && p.Guid != parameterGuid))
            {
                throw new ArgumentException(
                    $"Another parameter is already exposed as '{exposedName}' in AudioMixer at '{assetPath}'.");
            }

            // Group exposing and renaming so a single Undo reverts both.
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.RecordObject(mixer, "Expose Audio Mixer Parameter");

            if (parameters.All(p => p.Guid != parameterGuid))
            {
                if (resolved.Effect == null)
                {
                    AudioMixerControllerReflection.AddExposedParameter(mixer, target.Group, parameterGuid);
                }
                else
                {
                    AudioMixerControllerReflection.AddExposedEffectParameter(mixer, target.Group, resolved.Effect,
                        parameterGuid);
                }

                parameters = AudioMixerControllerReflection.GetExposedParameters(mixer);
            }

            // Exposing an already exposed parameter just renames it.
            var renamed = parameters
                .Select(p => p.Guid == parameterGuid
                    ? new AudioMixerControllerReflection.ExposedParameter(p.Guid, exposedName)
                    : p)
                .ToList();
            AudioMixerControllerReflection.SetExposedParameters(mixer, renamed);

            Undo.SetCurrentGroupName("Expose Audio Mixer Parameter");
            Undo.CollapseUndoOperations(undoGroup);
            Save(mixer);
        }

        /// <inheritdoc />
        public void UnexposeParameter(string assetPath, string exposedName)
        {
            if (string.IsNullOrEmpty(exposedName))
            {
                throw new ArgumentException("exposedName must not be empty.");
            }

            var mixer = LoadMixer(assetPath);
            var parameters = AudioMixerControllerReflection.GetExposedParameters(mixer);
            var matches = parameters.Where(p => p.Name == exposedName).ToList();
            if (matches.Count == 0)
            {
                var names = parameters.Count == 0 ? "none" : string.Join(", ", parameters.Select(p => p.Name));
                throw new ArgumentException(
                    $"No parameter is exposed as '{exposedName}' in AudioMixer at '{assetPath}'. " +
                    $"Exposed parameters: {names}.");
            }

            Undo.RecordObject(mixer, "Unexpose Audio Mixer Parameter");
            AudioMixerControllerReflection.RemoveExposedParameter(mixer, matches[0].Guid);
            Save(mixer);
        }

        /// <inheritdoc />
        public string AddSnapshot(string assetPath, string name, string copyFrom)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("name must not be empty.");
            }

            var mixer = LoadMixer(assetPath);

            // AudioMixer.FindSnapshot returns the first snapshot with a name, so names are kept unique.
            if (AudioMixerControllerReflection.GetSnapshots(mixer).Any(s => s.name == name))
            {
                throw new ArgumentException($"AudioMixer at '{assetPath}' already has a snapshot named '{name}'.");
            }

            var source = ResolveSnapshot(mixer, copyFrom, assetPath);

            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.RecordObject(mixer, "Add Audio Mixer Snapshot");
            var snapshot = AudioMixerControllerReflection.CloneSnapshot(mixer, source);
            snapshot.name = name;
            Undo.SetCurrentGroupName("Add Audio Mixer Snapshot");
            Undo.CollapseUndoOperations(undoGroup);
            Save(mixer, snapshot);

            return source.name;
        }

        /// <inheritdoc />
        public string RemoveSnapshot(string assetPath, string snapshot)
        {
            if (string.IsNullOrEmpty(snapshot))
            {
                throw new ArgumentException("snapshot must not be empty.");
            }

            var mixer = LoadMixer(assetPath);
            var target = ResolveSnapshot(mixer, snapshot, assetPath);
            if (AudioMixerControllerReflection.GetSnapshots(mixer).Length < 2)
            {
                throw new ArgumentException("The last snapshot of a mixer cannot be removed.");
            }

            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            AudioMixerControllerReflection.RemoveSnapshot(mixer, target);
            Undo.SetCurrentGroupName("Remove Audio Mixer Snapshot");
            Undo.CollapseUndoOperations(undoGroup);
            Save(mixer);

            var startSnapshot = AudioMixerControllerReflection.GetStartSnapshot(mixer);
            return startSnapshot == null ? string.Empty : startSnapshot.name;
        }

        /// <inheritdoc />
        public void SetAudioSourceOutput(int instanceId, int componentIndex, string assetPath, string group)
        {
            var go = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
            if (go == null)
            {
                throw new ArgumentException($"GameObject with instanceId {instanceId} not found.");
            }

            var sources = go.GetComponents<AudioSource>();
            if (sources.Length == 0)
            {
                throw new ArgumentException($"GameObject '{go.name}' has no AudioSource.");
            }

            if (componentIndex < 0 || componentIndex >= sources.Length)
            {
                throw new ArgumentException(
                    $"componentIndex {componentIndex} is out of range. '{go.name}' has {sources.Length} AudioSource(s).");
            }

            var mixer = LoadMixer(assetPath);
            var target = ResolveGroup(mixer, group, assetPath);

            var source = sources[componentIndex];
            Undo.RecordObject(source, "Set AudioSource Output");
            source.outputAudioMixerGroup = target.Group;
            // Keeps the change as an override when the AudioSource belongs to a prefab instance.
            PrefabUtility.RecordPrefabInstancePropertyModifications(source);
        }

        private static AudioMixer LoadMixer(string assetPath)
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(assetPath);
            if (mixer == null)
            {
                throw new ArgumentException($"AudioMixer not found at path '{assetPath}'.");
            }

            if (!AudioMixerControllerReflection.IsEditableMixer(mixer))
            {
                throw new ArgumentException($"AudioMixer at '{assetPath}' cannot be edited.");
            }

            return mixer;
        }

        /// <summary>
        /// Saves the asset. The changed sub-assets are marked dirty as well, since the asset is written only when
        /// one of its objects is dirty.
        /// </summary>
        private static void Save(AudioMixer mixer, params Object[] changedObjects)
        {
            foreach (var changed in changedObjects)
            {
                EditorUtility.SetDirty(changed);
            }

            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
        }

        private static void ValidateGroupName(string name, string argumentName, string slashHint)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException($"{argumentName} must not be empty.");
            }

            if (name.IndexOf(GroupPathSeparator) >= 0)
            {
                throw new ArgumentException(
                    $"{argumentName} must not contain '{GroupPathSeparator}' (got '{name}'). {slashHint}");
            }
        }

        /// <summary>
        /// Returns the effect type name as Unity spells it, matched ignoring case. Attenuation cannot be added.
        /// </summary>
        private static string ResolveEffectType(string effect)
        {
            if (string.IsNullOrEmpty(effect))
            {
                throw new ArgumentException("effect must not be empty.");
            }

            if (string.Equals(effect, AttenuationEffect, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    $"Every group has exactly one {AttenuationEffect} effect, so it cannot be added.");
            }

            var addable = AudioMixerControllerReflection.GetEffectTypeNames()
                .Where(n => n != AttenuationEffect)
                .ToList();
            var match = addable.FirstOrDefault(n => string.Equals(n, effect, StringComparison.OrdinalIgnoreCase));
            if (match == null)
            {
                throw new ArgumentException(
                    $"Unknown effect '{effect}'. Effects that can be added: {string.Join(", ", addable)}.");
            }

            return match;
        }

        private static Object ResolveSendTarget(GroupWithPath group, int effectIndex)
        {
            var effects = AudioMixerControllerReflection.GetEffects(group.Group);
            if (effectIndex >= 0)
            {
                var effect = GetEffect(group, effectIndex);
                if (!AudioMixerControllerReflection.CanBeSendTarget(effect))
                {
                    throw new ArgumentException(
                        $"A {SendEffect} effect cannot send to the {AudioMixerControllerReflection.GetEffectName(effect)} " +
                        $"effect at index {effectIndex} of '{group.Path}'. " +
                        $"It can send to a {ReceiveEffect} or {DuckVolumeEffect} effect.");
                }

                return effect;
            }

            if (effectIndex != -1)
            {
                throw new ArgumentException(
                    $"sendTargetEffectIndex must be 0 or more, or -1 to pick the only {ReceiveEffect} or " +
                    $"{DuckVolumeEffect} effect of the group (got {effectIndex}).");
            }

            var candidates = Enumerable.Range(0, effects.Length)
                .Where(i => AudioMixerControllerReflection.CanBeSendTarget(effects[i]))
                .ToList();
            if (candidates.Count == 0)
            {
                throw new ArgumentException(
                    $"Group '{group.Path}' has no {ReceiveEffect} or {DuckVolumeEffect} effect to send to. " +
                    "Add one to it first.");
            }

            if (candidates.Count > 1)
            {
                throw new ArgumentException(
                    $"Group '{group.Path}' has several effects a {SendEffect} effect can send to " +
                    $"({DescribeEffects(effects, candidates)}). Give sendTargetEffectIndex.");
            }

            return effects[candidates[0]];
        }

        private static Object GetEffect(GroupWithPath group, int effectIndex)
        {
            var effects = AudioMixerControllerReflection.GetEffects(group.Group);
            if (effectIndex < 0 || effectIndex >= effects.Length)
            {
                throw new ArgumentException(
                    $"Effect index {effectIndex} is out of range. Effects of '{group.Path}': " +
                    $"{DescribeEffects(effects, Enumerable.Range(0, effects.Length))}.");
            }

            return effects[effectIndex];
        }

        private static string DescribeEffects(Object[] effects, IEnumerable<int> indices)
        {
            return string.Join(", ",
                indices.Select(i => $"{i}: {AudioMixerControllerReflection.GetEffectName(effects[i])}"));
        }

        /// <summary>
        /// Whether the effect has a mix level, as the Audio Mixer window shows one: the send level of a Send effect,
        /// or the wet level of an effect with wet mixing on.
        /// </summary>
        private static bool HasMixLevel(Object effect, string effectName)
        {
            if (effectName == SendEffect)
            {
                return true;
            }

            return effectName != AttenuationEffect && effectName != ReceiveEffect && effectName != DuckVolumeEffect &&
                   AudioMixerControllerReflection.IsWetMixEnabled(effect);
        }

        private static ParameterTarget ResolveParameter(GroupWithPath group, int effectIndex, string parameter)
        {
            if (string.IsNullOrEmpty(parameter))
            {
                throw new ArgumentException("parameter must not be empty.");
            }

            if (effectIndex == -1)
            {
                return ResolveGroupParameter(group, parameter);
            }

            if (effectIndex < 0)
            {
                throw new ArgumentException(
                    $"effectIndex must be 0 or more, or -1 for a group parameter (got {effectIndex}).");
            }

            var effect = GetEffect(group, effectIndex);
            var effectName = AudioMixerControllerReflection.GetEffectName(effect);
            var subject = $"the {effectName} effect at index {effectIndex} of '{group.Path}'";
            var hasMixLevel = HasMixLevel(effect, effectName);

            if (string.Equals(parameter, AudioMixerParameters.Mix, StringComparison.OrdinalIgnoreCase))
            {
                if (!hasMixLevel)
                {
                    var reason = effectName == AttenuationEffect || effectName == ReceiveEffect ||
                                 effectName == DuckVolumeEffect
                        ? "."
                        : ": wet mixing is off. Turn on 'Allow Wet Mixing' for it in the Audio Mixer window first.";
                    throw new ArgumentException($"{Capitalize(subject)} has no mix level{reason}");
                }

                return new ParameterTarget(ParameterKind.MixLevel, effect, AudioMixerParameters.Mix,
                    AudioMixerControllerReflection.GetMixLevelGuid(effect),
                    AudioMixerControllerReflection.GetMinVolume(), AudioMixerControllerReflection.GetMaxMixLevel(),
                    $"The mix level of {subject}");
            }

            var definitions = AudioMixerControllerReflection.GetEffectParameterDefinitions(effectName);
            var definition = definitions.FirstOrDefault(
                d => string.Equals(d.Name, parameter, StringComparison.OrdinalIgnoreCase));
            if (definition.Name == null)
            {
                var available = definitions.Select(d => d.Name).ToList();
                if (hasMixLevel)
                {
                    available.Add(AudioMixerParameters.Mix);
                }

                if (available.Count == 0)
                {
                    var hint = effectName == AttenuationEffect
                        ? $" Its volume is the group's '{AudioMixerParameters.Volume}': omit effectIndex."
                        : string.Empty;
                    throw new ArgumentException($"{Capitalize(subject)} has no parameters.{hint}");
                }

                throw new ArgumentException(
                    $"{Capitalize(subject)} has no parameter '{parameter}'. Parameters: {string.Join(", ", available)}.");
            }

            return new ParameterTarget(ParameterKind.EffectParameter, effect, definition.Name,
                AudioMixerControllerReflection.GetEffectParameterGuid(effect, definition.Name), definition.Min,
                definition.Max, $"The {definition.Name} of {subject}");
        }

        private static ParameterTarget ResolveGroupParameter(GroupWithPath group, string parameter)
        {
            if (string.Equals(parameter, AudioMixerParameters.Volume, StringComparison.OrdinalIgnoreCase))
            {
                return new ParameterTarget(ParameterKind.Volume, null, AudioMixerParameters.Volume,
                    AudioMixerControllerReflection.GetVolumeGuid(group.Group),
                    AudioMixerControllerReflection.GetMinVolume(), AudioMixerControllerReflection.GetMaxVolume(),
                    $"The volume of '{group.Path}'");
            }

            if (string.Equals(parameter, AudioMixerParameters.Pitch, StringComparison.OrdinalIgnoreCase))
            {
                return new ParameterTarget(ParameterKind.Pitch, null, AudioMixerParameters.Pitch,
                    AudioMixerControllerReflection.GetPitchGuid(group.Group), MinPitch, MaxPitch,
                    $"The pitch of '{group.Path}'");
            }

            throw new ArgumentException(
                $"Unsupported group parameter '{parameter}'. Supported: {AudioMixerParameters.Volume}, " +
                $"{AudioMixerParameters.Pitch}. For an effect parameter, give effectIndex.");
        }

        private static void SetValue(AudioMixer mixer, AudioMixerGroup group, ParameterTarget parameter,
            AudioMixerSnapshot snapshot, float value)
        {
            switch (parameter.Kind)
            {
                case ParameterKind.Volume:
                    AudioMixerControllerReflection.SetVolume(mixer, group, snapshot, value);
                    break;
                case ParameterKind.Pitch:
                    AudioMixerControllerReflection.SetPitch(mixer, group, snapshot, value);
                    break;
                case ParameterKind.MixLevel:
                    AudioMixerControllerReflection.SetMixLevel(mixer, parameter.Effect, snapshot, value);
                    break;
                default:
                    AudioMixerControllerReflection.SetEffectParameterValue(mixer, parameter.Effect, snapshot,
                        parameter.Name, value);
                    break;
            }
        }

        /// <summary>
        /// Finds a snapshot by name. An empty name means the start snapshot.
        /// </summary>
        private static AudioMixerSnapshot ResolveSnapshot(AudioMixer mixer, string snapshot, string assetPath)
        {
            if (string.IsNullOrEmpty(snapshot))
            {
                return AudioMixerControllerReflection.GetStartSnapshot(mixer);
            }

            var snapshots = AudioMixerControllerReflection.GetSnapshots(mixer);
            var match = snapshots.FirstOrDefault(s => s.name == snapshot);
            if (match == null)
            {
                throw new ArgumentException(
                    $"Snapshot '{snapshot}' not found in AudioMixer at '{assetPath}'. " +
                    $"Snapshots: {string.Join(", ", snapshots.Select(s => s.name))}.");
            }

            return match;
        }

        private static AudioMixerGroupEntry DescribeGroup(AudioMixer mixer, GroupWithPath group,
            List<GroupWithPath> groups, AudioMixerSnapshot[] snapshots)
        {
            // One value for each snapshot.
            var volume = new float[snapshots.Length];
            var pitch = new float[snapshots.Length];
            for (var i = 0; i < snapshots.Length; i++)
            {
                volume[i] = AudioMixerControllerReflection.GetVolume(mixer, group.Group, snapshots[i]);
                pitch[i] = AudioMixerControllerReflection.GetPitch(mixer, group.Group, snapshots[i]);
            }

            var groupEffects = AudioMixerControllerReflection.GetEffects(group.Group);
            var effects = new List<AudioMixerEffectEntry>(groupEffects.Length);
            for (var i = 0; i < groupEffects.Length; i++)
            {
                effects.Add(DescribeEffect(mixer, groupEffects[i], i, groups, snapshots));
            }

            return new AudioMixerGroupEntry(group.Group.name, group.Path, volume, pitch, effects);
        }

        private static AudioMixerEffectEntry DescribeEffect(AudioMixer mixer, Object effect, int index,
            List<GroupWithPath> groups, AudioMixerSnapshot[] snapshots)
        {
            var effectName = AudioMixerControllerReflection.GetEffectName(effect);
            var definitions = AudioMixerControllerReflection.GetEffectParameterDefinitions(effectName);

            // One more than the definitions, for the mix level.
            var parameters = new List<AudioMixerEffectParameterEntry>(definitions.Count + 1);
            for (var i = 0; i < definitions.Count; i++)
            {
                var definition = definitions[i];
                var values = new float[snapshots.Length];
                for (var j = 0; j < snapshots.Length; j++)
                {
                    values[j] = AudioMixerControllerReflection.GetEffectParameterValue(mixer, effect, snapshots[j],
                        definition.Name);
                }

                parameters.Add(new AudioMixerEffectParameterEntry(definition.Name, values, definition.Min,
                    definition.Max, definition.Units, definition.DisplayScale));
            }

            if (HasMixLevel(effect, effectName))
            {
                var mixLevels = new float[snapshots.Length];
                for (var i = 0; i < snapshots.Length; i++)
                {
                    mixLevels[i] = AudioMixerControllerReflection.GetMixLevel(mixer, effect, snapshots[i]);
                }

                parameters.Add(new AudioMixerEffectParameterEntry(AudioMixerParameters.Mix, mixLevels,
                    AudioMixerControllerReflection.GetMinVolume(), AudioMixerControllerReflection.GetMaxMixLevel(),
                    "dB", 1f));
            }

            var sendTargetGroup = string.Empty;
            var sendTargetEffectIndex = -1;
            var sendTarget = AudioMixerControllerReflection.GetSendTarget(effect);
            if (sendTarget != null)
            {
                foreach (var g in groups)
                {
                    var targetIndex = Array.IndexOf(AudioMixerControllerReflection.GetEffects(g.Group), sendTarget);
                    if (targetIndex >= 0)
                    {
                        sendTargetGroup = g.Path;
                        sendTargetEffectIndex = targetIndex;
                        break;
                    }
                }
            }

            return new AudioMixerEffectEntry(index, effectName, sendTargetGroup, sendTargetEffectIndex, parameters);
        }

        private static AudioMixerExposedParameterEntry DescribeExposedParameter(
            AudioMixerControllerReflection.ExposedParameter parameter, List<GroupWithPath> groups)
        {
            foreach (var g in groups)
            {
                if (AudioMixerControllerReflection.GetVolumeGuid(g.Group) == parameter.Guid)
                {
                    return new AudioMixerExposedParameterEntry(parameter.Name, g.Path, -1,
                        AudioMixerParameters.Volume);
                }

                if (AudioMixerControllerReflection.GetPitchGuid(g.Group) == parameter.Guid)
                {
                    return new AudioMixerExposedParameterEntry(parameter.Name, g.Path, -1, AudioMixerParameters.Pitch);
                }

                var effects = AudioMixerControllerReflection.GetEffects(g.Group);
                for (var i = 0; i < effects.Length; i++)
                {
                    var effectParameter = FindEffectParameter(effects[i], parameter.Guid);
                    if (effectParameter != null)
                    {
                        return new AudioMixerExposedParameterEntry(parameter.Name, g.Path, i, effectParameter);
                    }
                }
            }

            return new AudioMixerExposedParameterEntry(parameter.Name, string.Empty, -1, AudioMixerParameters.Other);
        }

        /// <summary>
        /// Returns the name of the effect's parameter with the GUID, or null.
        /// </summary>
        private static string FindEffectParameter(Object effect, GUID guid)
        {
            if (AudioMixerControllerReflection.GetMixLevelGuid(effect) == guid)
            {
                return AudioMixerParameters.Mix;
            }

            var effectName = AudioMixerControllerReflection.GetEffectName(effect);
            foreach (var definition in AudioMixerControllerReflection.GetEffectParameterDefinitions(effectName))
            {
                if (AudioMixerControllerReflection.GetEffectParameterGuid(effect, definition.Name) == guid)
                {
                    return definition.Name;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds a group by its full path from the master group (e.g. "Master/Music") or by its name (e.g. "Music").
        /// </summary>
        private static GroupWithPath ResolveGroup(AudioMixer mixer, string group, string assetPath)
        {
            if (string.IsNullOrEmpty(group))
            {
                throw new ArgumentException("group must not be empty.");
            }

            var groups = CollectGroups(mixer);
            var byPath = groups.FirstOrDefault(g => g.Path == group);
            if (byPath.Group != null)
            {
                return byPath;
            }

            var byName = groups.Where(g => g.Group.name == group).ToList();
            if (byName.Count == 1)
            {
                return byName[0];
            }

            var available = string.Join(", ", groups.Select(g => g.Path));
            if (byName.Count == 0)
            {
                throw new ArgumentException(
                    $"Group '{group}' not found in AudioMixer at '{assetPath}'. Available groups: {available}.");
            }

            throw new ArgumentException(
                $"Group name '{group}' is ambiguous in AudioMixer at '{assetPath}'. " +
                $"Specify the path instead: {string.Join(", ", byName.Select(g => g.Path))}.");
        }

        /// <summary>
        /// Lists every group depth-first from the master group, with paths like "Master/Music/BGM".
        /// </summary>
        private static List<GroupWithPath> CollectGroups(AudioMixer mixer)
        {
            var result = new List<GroupWithPath>();
            var master = AudioMixerControllerReflection.GetMasterGroup(mixer);
            if (master != null)
            {
                CollectGroups(master, master.name, null, string.Empty, result);
            }

            return result;
        }

        private static void CollectGroups(AudioMixerGroup group, string path, AudioMixerGroup parent,
            string parentPath, List<GroupWithPath> result)
        {
            result.Add(new GroupWithPath(group, path, parent, parentPath));
            foreach (var child in AudioMixerControllerReflection.GetChildren(group))
            {
                CollectGroups(child, path + GroupPathSeparator + child.name, group, path, result);
            }
        }

        private static string Format(float value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static string Capitalize(string text)
        {
            return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        /// <summary>
        /// A group with its path from the master group, and its parent (null for the master group).
        /// </summary>
        private readonly struct GroupWithPath
        {
            public readonly AudioMixerGroup Group;
            public readonly string Path;
            public readonly AudioMixerGroup Parent;
            public readonly string ParentPath;

            public GroupWithPath(AudioMixerGroup group, string path, AudioMixerGroup parent, string parentPath)
            {
                Group = group;
                Path = path;
                Parent = parent;
                ParentPath = parentPath;
            }
        }

        private enum ParameterKind
        {
            Volume,
            Pitch,
            MixLevel,
            EffectParameter
        }

        /// <summary>
        /// A group or effect parameter resolved from the arguments, with its allowed range.
        /// </summary>
        private readonly struct ParameterTarget
        {
            public readonly ParameterKind Kind;

            /// <summary>
            /// The effect the parameter belongs to, or null for a group parameter.
            /// </summary>
            public readonly Object Effect;

            public readonly string Name;
            public readonly GUID Guid;
            public readonly float Min;
            public readonly float Max;

            /// <summary>
            /// The parameter in words for error messages (e.g. "The volume of 'Master/Music'").
            /// </summary>
            public readonly string Description;

            public ParameterTarget(ParameterKind kind, Object effect, string name, GUID guid, float min, float max,
                string description)
            {
                Kind = kind;
                Effect = effect;
                Name = name;
                Guid = guid;
                Min = min;
                Max = max;
                Description = description;
            }
        }
    }
}
