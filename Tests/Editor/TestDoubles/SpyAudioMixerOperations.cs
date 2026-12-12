using System;
using System.Collections.Generic;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Tests.TestDoubles
{
    /// <summary>
    /// Records the calls to <see cref="IAudioMixerOperations"/> and returns fixed results.
    /// </summary>
    internal sealed class SpyAudioMixerOperations : IAudioMixerOperations
    {
        public int CreateCallCount { get; private set; }
        public string LastCreateAssetPath { get; private set; }

        public int GetCallCount { get; private set; }
        public string LastGetAssetPath { get; private set; }

        public GetAudioMixerResponse GetResult { get; set; } = new GetAudioMixerResponse(
            new List<AudioMixerGroupEntry>
            {
                new AudioMixerGroupEntry("Master", "Master", new[] { 0f }, new[] { 1f },
                    new List<AudioMixerEffectEntry>
                    {
                        new AudioMixerEffectEntry(0, "Attenuation", "", -1,
                            new List<AudioMixerEffectParameterEntry>())
                    })
            },
            new List<AudioMixerSnapshotEntry> { new AudioMixerSnapshotEntry("Snapshot", true) },
            new List<AudioMixerExposedParameterEntry>());

        /// <summary>
        /// Thrown by every operation when set, to simulate an unsupported Unity version.
        /// </summary>
        public Exception ExceptionToThrow { get; set; }

        public int AddGroupCallCount { get; private set; }
        public string LastAddGroupAssetPath { get; private set; }
        public string LastAddGroupName { get; private set; }
        public string LastAddGroupParent { get; private set; }

        public int RenameGroupCallCount { get; private set; }
        public string LastRenameGroup { get; private set; }
        public string LastRenameNewName { get; private set; }

        public int RemoveGroupCallCount { get; private set; }
        public string LastRemoveGroup { get; private set; }

        public int AddEffectCallCount { get; private set; }
        public string LastAddEffectGroup { get; private set; }
        public string LastAddEffect { get; private set; }
        public int LastAddEffectIndex { get; private set; }
        public string LastAddEffectSendTargetGroup { get; private set; }
        public int LastAddEffectSendTargetEffectIndex { get; private set; }

        public int RemoveEffectCallCount { get; private set; }
        public string LastRemoveEffectGroup { get; private set; }
        public int LastRemoveEffectIndex { get; private set; }

        public int SetParameterValueCallCount { get; private set; }
        public string LastSetValueGroup { get; private set; }
        public int LastSetValueEffectIndex { get; private set; }
        public string LastSetValueParameter { get; private set; }
        public float LastSetValue { get; private set; }
        public string LastSetValueSnapshot { get; private set; }

        public int ExposeParameterCallCount { get; private set; }
        public string LastExposeAssetPath { get; private set; }
        public string LastExposeGroup { get; private set; }
        public int LastExposeEffectIndex { get; private set; }
        public string LastExposeParameter { get; private set; }
        public string LastExposeName { get; private set; }

        public int UnexposeParameterCallCount { get; private set; }
        public string LastUnexposeName { get; private set; }

        public int AddSnapshotCallCount { get; private set; }
        public string LastAddSnapshotName { get; private set; }
        public string LastAddSnapshotCopyFrom { get; private set; }

        public int RemoveSnapshotCallCount { get; private set; }
        public string LastRemoveSnapshot { get; private set; }

        public int SetOutputCallCount { get; private set; }
        public int LastSetOutputInstanceId { get; private set; }
        public int LastSetOutputComponentIndex { get; private set; }
        public string LastSetOutputAssetPath { get; private set; }
        public string LastSetOutputGroup { get; private set; }

        public CreateAudioMixerResponse Create(string assetPath)
        {
            ThrowIfRequested();
            CreateCallCount++;
            LastCreateAssetPath = assetPath;
            return new CreateAudioMixerResponse(true, assetPath);
        }

        public GetAudioMixerResponse Get(string assetPath)
        {
            ThrowIfRequested();
            GetCallCount++;
            LastGetAssetPath = assetPath;
            return GetResult;
        }

        public AddAudioMixerGroupResponse AddGroup(string assetPath, string groupName, string parentGroup)
        {
            ThrowIfRequested();
            AddGroupCallCount++;
            LastAddGroupAssetPath = assetPath;
            LastAddGroupName = groupName;
            LastAddGroupParent = parentGroup;
            return new AddAudioMixerGroupResponse(true, "Master/" + groupName);
        }

        public string RenameGroup(string assetPath, string group, string newName)
        {
            ThrowIfRequested();
            RenameGroupCallCount++;
            LastRenameGroup = group;
            LastRenameNewName = newName;
            return "Master/" + newName;
        }

        public string[] RemoveGroup(string assetPath, string group)
        {
            ThrowIfRequested();
            RemoveGroupCallCount++;
            LastRemoveGroup = group;
            return new[] { "Master/" + group, "Master/" + group + "/Child" };
        }

        public int AddEffect(string assetPath, string group, string effect, int index, string sendTargetGroup,
            int sendTargetEffectIndex)
        {
            ThrowIfRequested();
            AddEffectCallCount++;
            LastAddEffectGroup = group;
            LastAddEffect = effect;
            LastAddEffectIndex = index;
            LastAddEffectSendTargetGroup = sendTargetGroup;
            LastAddEffectSendTargetEffectIndex = sendTargetEffectIndex;
            return 1;
        }

        public string RemoveEffect(string assetPath, string group, int effectIndex)
        {
            ThrowIfRequested();
            RemoveEffectCallCount++;
            LastRemoveEffectGroup = group;
            LastRemoveEffectIndex = effectIndex;
            return "Lowpass";
        }

        public SetAudioMixerParameterValueResponse SetParameterValue(string assetPath, string group, int effectIndex,
            string parameter, float value, string snapshot)
        {
            ThrowIfRequested();
            SetParameterValueCallCount++;
            LastSetValueGroup = group;
            LastSetValueEffectIndex = effectIndex;
            LastSetValueParameter = parameter;
            LastSetValue = value;
            LastSetValueSnapshot = snapshot;
            return new SetAudioMixerParameterValueResponse(true, "Snapshot", value);
        }

        public void ExposeParameter(string assetPath, string group, int effectIndex, string parameter,
            string exposedName)
        {
            ThrowIfRequested();
            ExposeParameterCallCount++;
            LastExposeAssetPath = assetPath;
            LastExposeGroup = group;
            LastExposeEffectIndex = effectIndex;
            LastExposeParameter = parameter;
            LastExposeName = exposedName;
        }

        public void UnexposeParameter(string assetPath, string exposedName)
        {
            ThrowIfRequested();
            UnexposeParameterCallCount++;
            LastUnexposeName = exposedName;
        }

        public string AddSnapshot(string assetPath, string name, string copyFrom)
        {
            ThrowIfRequested();
            AddSnapshotCallCount++;
            LastAddSnapshotName = name;
            LastAddSnapshotCopyFrom = copyFrom;
            return "Snapshot";
        }

        public string RemoveSnapshot(string assetPath, string snapshot)
        {
            ThrowIfRequested();
            RemoveSnapshotCallCount++;
            LastRemoveSnapshot = snapshot;
            return "Snapshot";
        }

        public void SetAudioSourceOutput(int instanceId, int componentIndex, string assetPath, string group)
        {
            ThrowIfRequested();
            SetOutputCallCount++;
            LastSetOutputInstanceId = instanceId;
            LastSetOutputComponentIndex = componentIndex;
            LastSetOutputAssetPath = assetPath;
            LastSetOutputGroup = group;
        }

        private void ThrowIfRequested()
        {
            if (ExceptionToThrow != null)
            {
                throw ExceptionToThrow;
            }
        }
    }
}
