using System;
using System.Linq;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Infrastructures;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class AudioMixerOperationsAdapterTest
    {
        private const string TestFolder = "Assets/AudioMixerOperationsAdapterTest";
        private const string TestAssetPath = TestFolder + "/Test.mixer";

        private AudioMixerOperationsAdapter _adapter;
        private GameObject _gameObject;
        private int _undoGroup;

        [SetUp]
        public void SetUp()
        {
            // Start a new Undo group so TearDown can revert the scene changes the adapter records.
            Undo.IncrementCurrentGroup();
            _undoGroup = Undo.GetCurrentGroup();
            _adapter = new AudioMixerOperationsAdapter();
        }

        [TearDown]
        public void TearDown()
        {
            Undo.RevertAllDownToGroup(_undoGroup);
            if (_gameObject != null)
            {
                UnityEngine.Object.DestroyImmediate(_gameObject);
            }

            AssetDatabase.DeleteAsset(TestFolder);
        }

        [Test]
        public void Create_CreatesMixerWithMasterGroupAndSnapshot()
        {
            // Act
            var response = _adapter.Create(TestAssetPath);

            // Assert
            Assert.IsTrue(response.success);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AudioMixer>(TestAssetPath));
            var mixer = _adapter.Get(TestAssetPath);
            Assert.AreEqual(new[] { "Master" }, mixer.groups.Select(g => g.path).ToArray());
            Assert.AreEqual(1, mixer.snapshots.Count);
            Assert.IsTrue(mixer.snapshots[0].isStartSnapshot);
            Assert.IsEmpty(mixer.exposedParameters);
        }

        [Test]
        public void Create_Throws_WhenExtensionIsNotMixer()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.Create(TestFolder + "/Test.asset"));
        }

        [Test]
        public void Create_Throws_WhenAssetAlreadyExists()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.Create(TestAssetPath));
        }

        [Test]
        public void AddGroup_AddsGroupsUnderMasterAndNestedParent()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act
            var music = _adapter.AddGroup(TestAssetPath, "Music", null);
            var bgm = _adapter.AddGroup(TestAssetPath, "BGM", "Music");

            // Assert
            Assert.AreEqual("Master/Music", music.path);
            Assert.AreEqual("Master/Music/BGM", bgm.path);
            var groups = _adapter.Get(TestAssetPath).groups;
            Assert.AreEqual(new[] { "Master", "Master/Music", "Master/Music/BGM" },
                groups.Select(g => g.path).ToArray());
            var runtimeMixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(TestAssetPath);
            Assert.AreEqual(1, runtimeMixer.FindMatchingGroups("Master/Music/BGM").Length);
        }

        [Test]
        public void AddGroup_Throws_WhenSiblingWithSameNameExists()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Music", "Master");

            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.AddGroup(TestAssetPath, "Music", "Master"));
        }

        [Test]
        public void AddGroup_Throws_WhenParentNotFound()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act & Assert
            var ex = Assert.Throws<ArgumentException>(() => _adapter.AddGroup(TestAssetPath, "Music", "Missing"));
            StringAssert.Contains("Master", ex.Message);
        }

        [Test]
        public void ExposeParameter_ExposesVolumeUnderGivenName()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Music", null);

            // Act
            _adapter.ExposeParameter(TestAssetPath, "Music", -1, "volume", "MusicVolume");

            // Assert
            var parameter = _adapter.Get(TestAssetPath).exposedParameters.Single();
            Assert.AreEqual("MusicVolume", parameter.name);
            Assert.AreEqual("Master/Music", parameter.groupPath);
            Assert.AreEqual(AudioMixerParameters.Volume, parameter.parameter);

            var runtimeMixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(TestAssetPath);
            Assert.IsTrue(runtimeMixer.GetFloat("MusicVolume", out _));
        }

        [Test]
        public void ExposeParameter_ExposesPitch()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act
            _adapter.ExposeParameter(TestAssetPath, "Master", -1, "Pitch", "MasterPitch");

            // Assert
            var parameter = _adapter.Get(TestAssetPath).exposedParameters.Single();
            Assert.AreEqual("MasterPitch", parameter.name);
            Assert.AreEqual(AudioMixerParameters.Pitch, parameter.parameter);
        }

        [Test]
        public void ExposeParameter_RenamesAlreadyExposedParameter()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.ExposeParameter(TestAssetPath, "Master", -1, "volume", "OldName");

            // Act
            _adapter.ExposeParameter(TestAssetPath, "Master", -1, "volume", "NewName");

            // Assert
            var parameter = _adapter.Get(TestAssetPath).exposedParameters.Single();
            Assert.AreEqual("NewName", parameter.name);
        }

        [Test]
        public void ExposeParameter_Throws_WhenNameIsUsedByAnotherParameter()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.ExposeParameter(TestAssetPath, "Master", -1, "volume", "Shared");

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                _adapter.ExposeParameter(TestAssetPath, "Master", -1, "pitch", "Shared"));
        }

        [Test]
        public void ExposeParameter_Throws_WhenParameterIsUnsupported()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                _adapter.ExposeParameter(TestAssetPath, "Master", -1, "send", "Send"));
        }

        [Test]
        public void ExposeParameter_ExposesEffectParameter()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddEffect(TestAssetPath, "Master", "Lowpass", -1, null, -1);

            // Act
            _adapter.ExposeParameter(TestAssetPath, "Master", 1, "cutoff freq", "Cutoff");

            // Assert
            var parameter = _adapter.Get(TestAssetPath).exposedParameters.Single();
            Assert.AreEqual(("Cutoff", "Master", 1, "Cutoff freq"),
                (parameter.name, parameter.groupPath, parameter.effectIndex, parameter.parameter));
            var runtimeMixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(TestAssetPath);
            Assert.IsTrue(runtimeMixer.GetFloat("Cutoff", out _));
        }

        [Test]
        public void UnexposeParameter_RemovesExposedParameter()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.ExposeParameter(TestAssetPath, "Master", -1, "volume", "MasterVolume");

            // Act
            _adapter.UnexposeParameter(TestAssetPath, "MasterVolume");

            // Assert
            Assert.IsEmpty(_adapter.Get(TestAssetPath).exposedParameters);
        }

        [Test]
        public void UnexposeParameter_Throws_WhenNameIsNotExposed()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.UnexposeParameter(TestAssetPath, "Missing"));
        }

        [Test]
        public void Get_ReturnsVolumePitchAndAttenuationOfGroup()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act
            var master = _adapter.Get(TestAssetPath).groups.Single();

            // Assert
            Assert.AreEqual(new[] { 0f }, master.volume);
            Assert.AreEqual(new[] { 1f }, master.pitch);
            Assert.AreEqual(new[] { "Attenuation" }, master.effects.Select(e => e.name).ToArray());
            Assert.IsEmpty(master.effects[0].parameters);
        }

        [Test]
        public void RenameGroup_RenamesGroupAndKeepsChildren()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Music", null);
            _adapter.AddGroup(TestAssetPath, "BGM", "Music");

            // Act
            var path = _adapter.RenameGroup(TestAssetPath, "Music", "Songs");

            // Assert
            Assert.AreEqual("Master/Songs", path);
            Assert.AreEqual(new[] { "Master", "Master/Songs", "Master/Songs/BGM" },
                _adapter.Get(TestAssetPath).groups.Select(g => g.path).ToArray());
        }

        [Test]
        public void RenameGroup_Throws_WhenSiblingHasNewName()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Music", null);
            _adapter.AddGroup(TestAssetPath, "Voice", null);

            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.RenameGroup(TestAssetPath, "Voice", "Music"));
        }

        [Test]
        public void RemoveGroup_RemovesGroupWithChildrenAndTheirExposedParameters()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Music", null);
            _adapter.AddGroup(TestAssetPath, "BGM", "Music");
            _adapter.ExposeParameter(TestAssetPath, "BGM", -1, "volume", "BgmVolume");

            // Act
            var removed = _adapter.RemoveGroup(TestAssetPath, "Music");

            // Assert
            Assert.AreEqual(new[] { "Master/Music", "Master/Music/BGM" }, removed);
            var mixer = _adapter.Get(TestAssetPath);
            Assert.AreEqual(new[] { "Master" }, mixer.groups.Select(g => g.path).ToArray());
            Assert.IsEmpty(mixer.exposedParameters);
        }

        [Test]
        public void RemoveGroup_Throws_WhenGroupIsMaster()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.RemoveGroup(TestAssetPath, "Master"));
        }

        [Test]
        public void AddEffect_InsertsEffectAtIndex()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddEffect(TestAssetPath, "Master", "lowpass", -1, null, -1);

            // Act
            var index = _adapter.AddEffect(TestAssetPath, "Master", "Highpass", 0, null, -1);

            // Assert
            Assert.AreEqual(0, index);
            var effects = _adapter.Get(TestAssetPath).groups.Single().effects;
            Assert.AreEqual(new[] { "Highpass", "Attenuation", "Lowpass" }, effects.Select(e => e.name).ToArray());
            var cutoff = effects[2].parameters.Single(p => p.name == "Cutoff freq");
            Assert.AreEqual(("Hz", 10f, 22000f), (cutoff.units, cutoff.min, cutoff.max));
        }

        [Test]
        public void AddEffect_Throws_WhenEffectIsUnknown()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act & Assert
            var ex = Assert.Throws<ArgumentException>(() =>
                _adapter.AddEffect(TestAssetPath, "Master", "Missing", -1, null, -1));
            StringAssert.Contains("SFX Reverb", ex.Message);
        }

        [Test]
        public void AddEffect_Throws_WhenEffectIsAttenuation()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                _adapter.AddEffect(TestAssetPath, "Master", "Attenuation", -1, null, -1));
        }

        [Test]
        public void AddEffect_Throws_WhenSendTargetIsGivenForAnotherEffect()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Music", null);

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                _adapter.AddEffect(TestAssetPath, "Master", "Lowpass", -1, "Music", -1));
        }

        [Test]
        public void AddEffect_SendsToOnlyReceiveOfTargetGroup()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Music", null);
            _adapter.AddGroup(TestAssetPath, "Voice", null);
            _adapter.AddEffect(TestAssetPath, "Music", "Receive", -1, null, -1);

            // Act
            var index = _adapter.AddEffect(TestAssetPath, "Voice", "Send", -1, "Music", -1);

            // Assert
            var send = _adapter.Get(TestAssetPath).groups.Single(g => g.path == "Master/Voice").effects[index];
            Assert.AreEqual(("Send", "Master/Music", 1), (send.name, send.sendTargetGroup, send.sendTargetEffectIndex));
            var mix = send.parameters.Single();
            Assert.AreEqual((AudioMixerParameters.Mix, -80f), (mix.name, mix.values[0]));
        }

        [Test]
        public void AddEffect_Throws_WhenTargetGroupHasNoReceive()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Music", null);

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                _adapter.AddEffect(TestAssetPath, "Master", "Send", -1, "Music", -1));
        }

        [Test]
        public void AddEffect_Throws_WhenSendMakesFeedbackLoop_AndLeavesGroupUnchanged()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Music", null);
            _adapter.AddEffect(TestAssetPath, "Music", "Duck Volume", -1, null, -1);

            // Act & Assert
            // Master mixes Music, so sending from Master back into Music loops.
            Assert.Throws<ArgumentException>(() =>
                _adapter.AddEffect(TestAssetPath, "Master", "Send", -1, "Music", -1));
            var master = _adapter.Get(TestAssetPath).groups.Single(g => g.path == "Master");
            Assert.AreEqual(new[] { "Attenuation" }, master.effects.Select(e => e.name).ToArray());
        }

        [Test]
        public void RemoveEffect_RemovesEffectAndClearsSendsToIt()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Music", null);
            _adapter.AddGroup(TestAssetPath, "Voice", null);
            _adapter.AddEffect(TestAssetPath, "Music", "Receive", -1, null, -1);
            _adapter.AddEffect(TestAssetPath, "Voice", "Send", -1, "Music", -1);

            // Act
            var removed = _adapter.RemoveEffect(TestAssetPath, "Music", 1);

            // Assert
            Assert.AreEqual("Receive", removed);
            var groups = _adapter.Get(TestAssetPath).groups;
            Assert.AreEqual(new[] { "Attenuation" },
                groups.Single(g => g.path == "Master/Music").effects.Select(e => e.name).ToArray());
            var send = groups.Single(g => g.path == "Master/Voice").effects[1];
            Assert.AreEqual(("", -1), (send.sendTargetGroup, send.sendTargetEffectIndex));
        }

        [Test]
        public void RemoveEffect_Throws_WhenEffectIsAttenuation()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.RemoveEffect(TestAssetPath, "Master", 0));
        }

        [Test]
        public void SetParameterValue_SetsGroupVolumeInStartSnapshot()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act
            var response = _adapter.SetParameterValue(TestAssetPath, "Master", -1, "volume", -6f, null);

            // Assert
            Assert.AreEqual(-6f, response.value);
            var mixer = _adapter.Get(TestAssetPath);
            Assert.AreEqual(mixer.snapshots[0].name, response.snapshot);
            Assert.AreEqual(new[] { -6f }, mixer.groups.Single().volume);
        }

        [Test]
        public void SetParameterValue_SetsEffectParameterInNamedSnapshot()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddEffect(TestAssetPath, "Master", "Lowpass", -1, null, -1);
            _adapter.AddSnapshot(TestAssetPath, "Muffled", null);

            // Act
            _adapter.SetParameterValue(TestAssetPath, "Master", 1, "Cutoff freq", 800f, "Muffled");

            // Assert
            var cutoff = _adapter.Get(TestAssetPath).groups.Single().effects[1].parameters
                .Single(p => p.name == "Cutoff freq");
            Assert.AreEqual(new[] { 5000f, 800f }, cutoff.values);
        }

        [Test]
        public void SetParameterValue_Throws_WhenValueIsOutOfRange()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act & Assert
            var ex = Assert.Throws<ArgumentException>(() =>
                _adapter.SetParameterValue(TestAssetPath, "Master", -1, "pitch", 20f, null));
            StringAssert.Contains("between", ex.Message);
            Assert.AreEqual(new[] { 1f }, _adapter.Get(TestAssetPath).groups.Single().pitch);
        }

        [Test]
        public void SetParameterValue_Throws_WhenEffectHasNoMixLevel()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddEffect(TestAssetPath, "Master", "Lowpass", -1, null, -1);

            // Act & Assert
            var ex = Assert.Throws<ArgumentException>(() =>
                _adapter.SetParameterValue(TestAssetPath, "Master", 1, AudioMixerParameters.Mix, 0f, null));
            StringAssert.Contains("Allow Wet Mixing", ex.Message);
        }

        [Test]
        public void SetParameterValue_Throws_WhenSnapshotNotFound()
        {
            // Arrange
            _adapter.Create(TestAssetPath);

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                _adapter.SetParameterValue(TestAssetPath, "Master", -1, "volume", 0f, "Missing"));
        }

        [Test]
        public void AddSnapshot_CopiesValuesOfSourceSnapshot()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddSnapshot(TestAssetPath, "Paused", null);
            _adapter.SetParameterValue(TestAssetPath, "Master", -1, "volume", -20f, "Paused");

            // Act
            var copiedFrom = _adapter.AddSnapshot(TestAssetPath, "Quiet", "Paused");

            // Assert
            Assert.AreEqual("Paused", copiedFrom);
            var mixer = _adapter.Get(TestAssetPath);
            Assert.AreEqual(3, mixer.snapshots.Count);
            Assert.AreEqual("Quiet", mixer.snapshots[2].name);
            Assert.AreEqual(new[] { 0f, -20f, -20f }, mixer.groups.Single().volume);
        }

        [Test]
        public void AddSnapshot_Throws_WhenNameIsTaken()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddSnapshot(TestAssetPath, "Paused", null);

            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.AddSnapshot(TestAssetPath, "Paused", null));
        }

        [Test]
        public void RemoveSnapshot_MakesRemainingSnapshotTheStart_WhenStartSnapshotIsRemoved()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddSnapshot(TestAssetPath, "Paused", null);
            var start = _adapter.Get(TestAssetPath).snapshots[0].name;

            // Act
            var newStart = _adapter.RemoveSnapshot(TestAssetPath, start);

            // Assert
            Assert.AreEqual("Paused", newStart);
            var snapshot = _adapter.Get(TestAssetPath).snapshots.Single();
            Assert.AreEqual(("Paused", true), (snapshot.name, snapshot.isStartSnapshot));
        }

        [Test]
        public void RemoveSnapshot_Throws_WhenSnapshotIsTheLast()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            var start = _adapter.Get(TestAssetPath).snapshots[0].name;

            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.RemoveSnapshot(TestAssetPath, start));
        }

        [Test]
        public void SetAudioSourceOutput_RoutesAudioSourceToGroup()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _adapter.AddGroup(TestAssetPath, "Effect", null);
            _gameObject = new GameObject("AudioMixerOperationsAdapterTest");
            var source = _gameObject.AddComponent<AudioSource>();

            // Act
            _adapter.SetAudioSourceOutput(_gameObject.GetInstanceID(), 0, TestAssetPath, "Master/Effect");

            // Assert
            Assert.IsNotNull(source.outputAudioMixerGroup);
            Assert.AreEqual("Effect", source.outputAudioMixerGroup.name);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<AudioMixer>(TestAssetPath),
                source.outputAudioMixerGroup.audioMixer);
        }

        [Test]
        public void SetAudioSourceOutput_Throws_WhenGameObjectHasNoAudioSource()
        {
            // Arrange
            _adapter.Create(TestAssetPath);
            _gameObject = new GameObject("AudioMixerOperationsAdapterTest");

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                _adapter.SetAudioSourceOutput(_gameObject.GetInstanceID(), 0, TestAssetPath, "Master"));
        }

        [Test]
        public void Get_Throws_WhenMixerNotFound()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => _adapter.Get(TestFolder + "/Missing.mixer"));
        }
    }
}
