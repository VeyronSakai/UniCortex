using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Creates and edits AudioMixer assets, and routes AudioSources to their groups. Groups are given as a path from
    /// the master group (e.g. "Master/Music") or a name. Invalid arguments throw ArgumentException; an unsupported
    /// Unity version throws InvalidOperationException.
    /// </summary>
    internal interface IAudioMixerOperations
    {
        /// <summary>
        /// Creates a mixer with a Master group and one snapshot.
        /// </summary>
        CreateAudioMixerResponse Create(string assetPath);

        /// <summary>
        /// Returns the groups with their values and effects, the snapshots and the exposed parameters.
        /// </summary>
        GetAudioMixerResponse Get(string assetPath);

        /// <summary>
        /// Adds a child group. An empty parentGroup means the master group.
        /// </summary>
        AddAudioMixerGroupResponse AddGroup(string assetPath, string groupName, string parentGroup);

        /// <summary>
        /// Renames a group and returns its new path.
        /// </summary>
        string RenameGroup(string assetPath, string group, string newName);

        /// <summary>
        /// Removes a group with its children and returns the paths of the removed groups.
        /// </summary>
        string[] RemoveGroup(string assetPath, string group);

        /// <summary>
        /// Adds an effect at index (-1 for the end) and returns its index. A Send effect is connected to the
        /// effect at sendTargetEffectIndex of sendTargetGroup when sendTargetGroup is not empty.
        /// </summary>
        int AddEffect(string assetPath, string group, string effect, int index, string sendTargetGroup,
            int sendTargetEffectIndex);

        /// <summary>
        /// Removes the effect at effectIndex and returns its type.
        /// </summary>
        string RemoveEffect(string assetPath, string group, int effectIndex);

        /// <summary>
        /// Sets a group parameter (effectIndex -1) or an effect parameter in a snapshot (empty for the start
        /// snapshot).
        /// </summary>
        SetAudioMixerParameterValueResponse SetParameterValue(string assetPath, string group, int effectIndex,
            string parameter, float value, string snapshot);

        /// <summary>
        /// Exposes a group parameter (effectIndex -1) or an effect parameter under exposedName, or renames it when
        /// it is already exposed.
        /// </summary>
        void ExposeParameter(string assetPath, string group, int effectIndex, string parameter, string exposedName);

        /// <summary>
        /// Unexposes the parameter exposed under exposedName.
        /// </summary>
        void UnexposeParameter(string assetPath, string exposedName);

        /// <summary>
        /// Adds a snapshot copied from copyFrom (empty for the start snapshot) and returns the name it was copied
        /// from.
        /// </summary>
        string AddSnapshot(string assetPath, string name, string copyFrom);

        /// <summary>
        /// Removes a snapshot and returns the name of the start snapshot after the removal.
        /// </summary>
        string RemoveSnapshot(string assetPath, string snapshot);

        /// <summary>
        /// Routes the AudioSource at componentIndex of the GameObject to a group.
        /// </summary>
        void SetAudioSourceOutput(int instanceId, int componentIndex, string assetPath, string group);
    }
}
