using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.UseCases
{
    [TestFixture]
    internal sealed class AudioMixerUseCasesTest
    {
        private const string AssetPath = "Assets/Audio/Main.mixer";

        private FakeMainThreadDispatcher _dispatcher;
        private SpyAudioMixerOperations _ops;

        [SetUp]
        public void SetUp()
        {
            _dispatcher = new FakeMainThreadDispatcher();
            _ops = new SpyAudioMixerOperations();
        }

        [Test]
        public void CreateAudioMixer_CallsCreate_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new CreateAudioMixerUseCase(_dispatcher, _ops);

            // Act
            var result = useCase.ExecuteAsync(AssetPath, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.CreateCallCount);
            Assert.AreEqual(AssetPath, _ops.LastCreateAssetPath);
            Assert.AreEqual(1, _dispatcher.CallCount);
            Assert.IsTrue(result.success);
        }

        [Test]
        public void GetAudioMixer_CallsGet_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new GetAudioMixerUseCase(_dispatcher, _ops);

            // Act
            var result = useCase.ExecuteAsync(AssetPath, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.GetCallCount);
            Assert.AreEqual(AssetPath, _ops.LastGetAssetPath);
            Assert.AreEqual(1, _dispatcher.CallCount);
            Assert.AreSame(_ops.GetResult, result);
        }

        [Test]
        public void AddAudioMixerGroup_CallsAddGroup_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new AddAudioMixerGroupUseCase(_dispatcher, _ops);

            // Act
            var result = useCase.ExecuteAsync(AssetPath, "Music", "Master", CancellationToken.None)
                .GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.AddGroupCallCount);
            Assert.AreEqual(AssetPath, _ops.LastAddGroupAssetPath);
            Assert.AreEqual("Music", _ops.LastAddGroupName);
            Assert.AreEqual("Master", _ops.LastAddGroupParent);
            Assert.AreEqual(1, _dispatcher.CallCount);
            Assert.AreEqual("Master/Music", result.path);
        }

        [Test]
        public void ExposeAudioMixerParameter_CallsExposeParameter_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new ExposeAudioMixerParameterUseCase(_dispatcher, _ops);

            // Act
            useCase.ExecuteAsync(AssetPath, "Music", -1, "volume", "MusicVolume", CancellationToken.None)
                .GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.ExposeParameterCallCount);
            Assert.AreEqual(AssetPath, _ops.LastExposeAssetPath);
            Assert.AreEqual("Music", _ops.LastExposeGroup);
            Assert.AreEqual(-1, _ops.LastExposeEffectIndex);
            Assert.AreEqual("volume", _ops.LastExposeParameter);
            Assert.AreEqual("MusicVolume", _ops.LastExposeName);
            Assert.AreEqual(1, _dispatcher.CallCount);
        }

        [Test]
        public void RenameAudioMixerGroup_CallsRenameGroup_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new RenameAudioMixerGroupUseCase(_dispatcher, _ops);

            // Act
            var path = useCase.ExecuteAsync(AssetPath, "Music", "Songs", CancellationToken.None)
                .GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.RenameGroupCallCount);
            Assert.AreEqual(("Music", "Songs"), (_ops.LastRenameGroup, _ops.LastRenameNewName));
            Assert.AreEqual("Master/Songs", path);
            Assert.AreEqual(1, _dispatcher.CallCount);
        }

        [Test]
        public void RemoveAudioMixerGroup_CallsRemoveGroup_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new RemoveAudioMixerGroupUseCase(_dispatcher, _ops);

            // Act
            var removed = useCase.ExecuteAsync(AssetPath, "Music", CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.RemoveGroupCallCount);
            Assert.AreEqual("Music", _ops.LastRemoveGroup);
            Assert.AreEqual(new[] { "Master/Music", "Master/Music/Child" }, removed);
            Assert.AreEqual(1, _dispatcher.CallCount);
        }

        [Test]
        public void AddAudioMixerEffect_CallsAddEffect_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new AddAudioMixerEffectUseCase(_dispatcher, _ops);

            // Act
            var index = useCase.ExecuteAsync(AssetPath, "Voice", "Send", 2, "Music", 1, CancellationToken.None)
                .GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.AddEffectCallCount);
            Assert.AreEqual(("Voice", "Send", 2, "Music", 1),
                (_ops.LastAddEffectGroup, _ops.LastAddEffect, _ops.LastAddEffectIndex,
                    _ops.LastAddEffectSendTargetGroup, _ops.LastAddEffectSendTargetEffectIndex));
            Assert.AreEqual(1, index);
            Assert.AreEqual(1, _dispatcher.CallCount);
        }

        [Test]
        public void RemoveAudioMixerEffect_CallsRemoveEffect_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new RemoveAudioMixerEffectUseCase(_dispatcher, _ops);

            // Act
            var effect = useCase.ExecuteAsync(AssetPath, "Music", 1, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.RemoveEffectCallCount);
            Assert.AreEqual(("Music", 1), (_ops.LastRemoveEffectGroup, _ops.LastRemoveEffectIndex));
            Assert.AreEqual("Lowpass", effect);
            Assert.AreEqual(1, _dispatcher.CallCount);
        }

        [Test]
        public void SetAudioMixerParameterValue_CallsSetParameterValue_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new SetAudioMixerParameterValueUseCase(_dispatcher, _ops);

            // Act
            var response = useCase.ExecuteAsync(AssetPath, "Music", 1, "Cutoff freq", 800f, "Paused",
                CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.SetParameterValueCallCount);
            Assert.AreEqual(("Music", 1, "Cutoff freq", 800f, "Paused"),
                (_ops.LastSetValueGroup, _ops.LastSetValueEffectIndex, _ops.LastSetValueParameter, _ops.LastSetValue,
                    _ops.LastSetValueSnapshot));
            Assert.AreEqual(800f, response.value);
            Assert.AreEqual(1, _dispatcher.CallCount);
        }

        [Test]
        public void UnexposeAudioMixerParameter_CallsUnexposeParameter_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new UnexposeAudioMixerParameterUseCase(_dispatcher, _ops);

            // Act
            useCase.ExecuteAsync(AssetPath, "MusicVolume", CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.UnexposeParameterCallCount);
            Assert.AreEqual("MusicVolume", _ops.LastUnexposeName);
            Assert.AreEqual(1, _dispatcher.CallCount);
        }

        [Test]
        public void AddAudioMixerSnapshot_CallsAddSnapshot_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new AddAudioMixerSnapshotUseCase(_dispatcher, _ops);

            // Act
            var copiedFrom = useCase.ExecuteAsync(AssetPath, "Paused", "Snapshot", CancellationToken.None)
                .GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.AddSnapshotCallCount);
            Assert.AreEqual(("Paused", "Snapshot"), (_ops.LastAddSnapshotName, _ops.LastAddSnapshotCopyFrom));
            Assert.AreEqual("Snapshot", copiedFrom);
            Assert.AreEqual(1, _dispatcher.CallCount);
        }

        [Test]
        public void RemoveAudioMixerSnapshot_CallsRemoveSnapshot_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new RemoveAudioMixerSnapshotUseCase(_dispatcher, _ops);

            // Act
            var startSnapshot = useCase.ExecuteAsync(AssetPath, "Paused", CancellationToken.None)
                .GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.RemoveSnapshotCallCount);
            Assert.AreEqual("Paused", _ops.LastRemoveSnapshot);
            Assert.AreEqual("Snapshot", startSnapshot);
            Assert.AreEqual(1, _dispatcher.CallCount);
        }

        [Test]
        public void SetAudioSourceOutput_CallsSetAudioSourceOutput_And_DispatchesToMainThread()
        {
            // Arrange
            var useCase = new SetAudioSourceOutputUseCase(_dispatcher, _ops);

            // Act
            useCase.ExecuteAsync(123, 1, AssetPath, "Master/Music", CancellationToken.None)
                .GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(1, _ops.SetOutputCallCount);
            Assert.AreEqual(123, _ops.LastSetOutputInstanceId);
            Assert.AreEqual(1, _ops.LastSetOutputComponentIndex);
            Assert.AreEqual(AssetPath, _ops.LastSetOutputAssetPath);
            Assert.AreEqual("Master/Music", _ops.LastSetOutputGroup);
            Assert.AreEqual(1, _dispatcher.CallCount);
        }
    }
}
