using System;
using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Handlers.AudioMixer;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.Presentations
{
    [TestFixture]
    internal sealed class AudioMixerHandlersTest
    {
        private const string AssetPath = "Assets/Audio/Main.mixer";

        private SpyAudioMixerOperations _ops;
        private RequestRouter _router;

        [SetUp]
        public void SetUp()
        {
            _ops = new SpyAudioMixerOperations();
            var dispatcher = new FakeMainThreadDispatcher();
            _router = new RequestRouter();
            new CreateAudioMixerHandler(new CreateAudioMixerUseCase(dispatcher, _ops)).Register(_router);
            new AudioMixerHandler(new GetAudioMixerUseCase(dispatcher, _ops)).Register(_router);
            new AddAudioMixerGroupHandler(new AddAudioMixerGroupUseCase(dispatcher, _ops)).Register(_router);
            new ExposeAudioMixerParameterHandler(new ExposeAudioMixerParameterUseCase(dispatcher, _ops))
                .Register(_router);
            new SetAudioSourceOutputHandler(new SetAudioSourceOutputUseCase(dispatcher, _ops)).Register(_router);
            new RenameAudioMixerGroupHandler(new RenameAudioMixerGroupUseCase(dispatcher, _ops)).Register(_router);
            new RemoveAudioMixerGroupHandler(new RemoveAudioMixerGroupUseCase(dispatcher, _ops)).Register(_router);
            new AddAudioMixerEffectHandler(new AddAudioMixerEffectUseCase(dispatcher, _ops)).Register(_router);
            new RemoveAudioMixerEffectHandler(new RemoveAudioMixerEffectUseCase(dispatcher, _ops)).Register(_router);
            new SetAudioMixerParameterValueHandler(new SetAudioMixerParameterValueUseCase(dispatcher, _ops))
                .Register(_router);
            new UnexposeAudioMixerParameterHandler(new UnexposeAudioMixerParameterUseCase(dispatcher, _ops))
                .Register(_router);
            new AddAudioMixerSnapshotHandler(new AddAudioMixerSnapshotUseCase(dispatcher, _ops)).Register(_router);
            new RemoveAudioMixerSnapshotHandler(new RemoveAudioMixerSnapshotUseCase(dispatcher, _ops))
                .Register(_router);
        }

        private FakeRequestContext Post(string route, string body)
        {
            var context = new FakeRequestContext(HttpMethodType.Post, route, body);
            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();
            return context;
        }

        [Test]
        public void Create_Returns200_WhenValid()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerCreate, "{\"assetPath\":\"" + AssetPath + "\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains(AssetPath, context.ResponseBody);
            Assert.AreEqual(AssetPath, _ops.LastCreateAssetPath);
        }

        [Test]
        public void Create_Returns400_WhenBodyEmpty()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerCreate, "");

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            Assert.AreEqual(0, _ops.CreateCallCount);
        }

        [Test]
        public void Create_Returns400_WhenAssetPathMissing()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerCreate, "{}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("assetPath", context.ResponseBody);
            Assert.AreEqual(0, _ops.CreateCallCount);
        }

        [Test]
        public void Get_Returns200WithGroups_WhenValid()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.AudioMixer);
            context.SetQueryParameter(nameof(GetAudioMixerRequest.assetPath), AssetPath);

            // Act
            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"path\":\"Master\"", context.ResponseBody);
            StringAssert.Contains("\"isStartSnapshot\":true", context.ResponseBody);
            Assert.AreEqual(AssetPath, _ops.LastGetAssetPath);
        }

        [Test]
        public void Get_Returns400_WhenAssetPathMissing()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.AudioMixer);

            // Act
            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            Assert.AreEqual(0, _ops.GetCallCount);
        }

        [Test]
        public void AddGroup_Returns200_WhenValid()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerAddGroup,
                "{\"assetPath\":\"" + AssetPath + "\",\"groupName\":\"Music\",\"parentGroup\":\"Master\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("Master/Music", context.ResponseBody);
            Assert.AreEqual("Music", _ops.LastAddGroupName);
            Assert.AreEqual("Master", _ops.LastAddGroupParent);
        }

        [Test]
        public void AddGroup_Returns400_WhenGroupNameMissing()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerAddGroup, "{\"assetPath\":\"" + AssetPath + "\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("groupName", context.ResponseBody);
            Assert.AreEqual(0, _ops.AddGroupCallCount);
        }

        [Test]
        public void ExposeParameter_Returns200_WhenValid()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerExposeParameter,
                "{\"assetPath\":\"" + AssetPath +
                "\",\"group\":\"Music\",\"parameter\":\"volume\",\"exposedName\":\"MusicVolume\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual("Music", _ops.LastExposeGroup);
            Assert.AreEqual("volume", _ops.LastExposeParameter);
            Assert.AreEqual("MusicVolume", _ops.LastExposeName);
        }

        [Test]
        public void ExposeParameter_Returns400_WhenExposedNameMissing()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerExposeParameter,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Music\",\"parameter\":\"volume\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("exposedName", context.ResponseBody);
            Assert.AreEqual(0, _ops.ExposeParameterCallCount);
        }

        [Test]
        public void SetAudioSourceOutput_Returns200_WhenValid()
        {
            // Act
            var context = Post(ApiRoutes.AudioSourceSetOutput,
                "{\"instanceId\":123,\"componentIndex\":1,\"assetPath\":\"" + AssetPath +
                "\",\"group\":\"Master/Music\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual(123, _ops.LastSetOutputInstanceId);
            Assert.AreEqual(1, _ops.LastSetOutputComponentIndex);
            Assert.AreEqual("Master/Music", _ops.LastSetOutputGroup);
        }

        [Test]
        public void SetAudioSourceOutput_Returns400_WhenInstanceIdMissing()
        {
            // Act
            var context = Post(ApiRoutes.AudioSourceSetOutput,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Master\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("instanceId", context.ResponseBody);
            Assert.AreEqual(0, _ops.SetOutputCallCount);
        }

        [Test]
        public void Create_Returns400WithReason_WhenOperationIsUnsupported()
        {
            // Arrange
            _ops.ExceptionToThrow = new InvalidOperationException("AudioMixer editing is not supported.");

            // Act
            var context = Post(ApiRoutes.AudioMixerCreate, "{\"assetPath\":\"" + AssetPath + "\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("not supported", context.ResponseBody);
        }

        [Test]
        public void RenameGroup_Returns200WithPath_WhenValid()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerRenameGroup,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Music\",\"newName\":\"Songs\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"path\":\"Master/Songs\"", context.ResponseBody);
            Assert.AreEqual(("Music", "Songs"), (_ops.LastRenameGroup, _ops.LastRenameNewName));
        }

        [Test]
        public void RenameGroup_Returns400_WhenNewNameMissing()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerRenameGroup,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Music\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("newName", context.ResponseBody);
            Assert.AreEqual(0, _ops.RenameGroupCallCount);
        }

        [Test]
        public void RemoveGroup_Returns200WithRemovedPaths_WhenValid()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerRemoveGroup,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Music\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"removedPaths\":[\"Master/Music\",\"Master/Music/Child\"]", context.ResponseBody);
        }

        [Test]
        public void AddEffect_Returns200WithEffectIndex_WhenValid()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerAddEffect,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Voice\",\"effect\":\"Send\"," +
                "\"sendTargetGroup\":\"Music\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"effectIndex\":1", context.ResponseBody);
            Assert.AreEqual(("Send", -1, "Music", -1),
                (_ops.LastAddEffect, _ops.LastAddEffectIndex, _ops.LastAddEffectSendTargetGroup,
                    _ops.LastAddEffectSendTargetEffectIndex));
        }

        [Test]
        public void AddEffect_Returns400_WhenEffectMissing()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerAddEffect,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Voice\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("effect", context.ResponseBody);
            Assert.AreEqual(0, _ops.AddEffectCallCount);
        }

        [Test]
        public void RemoveEffect_Returns200WithEffectName_WhenValid()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerRemoveEffect,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Music\",\"effectIndex\":1}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"effect\":\"Lowpass\"", context.ResponseBody);
            Assert.AreEqual(1, _ops.LastRemoveEffectIndex);
        }

        [Test]
        public void SetParameterValue_Returns200_WhenValueIsZero()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerParameterValue,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Music\",\"parameter\":\"volume\",\"value\":0}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual((-1, "volume", 0f), (_ops.LastSetValueEffectIndex, _ops.LastSetValueParameter,
                _ops.LastSetValue));
        }

        [Test]
        public void SetParameterValue_Returns400_WhenValueMissing()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerParameterValue,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Music\",\"parameter\":\"volume\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("value", context.ResponseBody);
            Assert.AreEqual(0, _ops.SetParameterValueCallCount);
        }

        [Test]
        public void ExposeParameter_PassesEffectIndex()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerExposeParameter,
                "{\"assetPath\":\"" + AssetPath + "\",\"group\":\"Music\",\"effectIndex\":1," +
                "\"parameter\":\"Cutoff freq\",\"exposedName\":\"Cutoff\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual(1, _ops.LastExposeEffectIndex);
        }

        [Test]
        public void UnexposeParameter_Returns200_WhenValid()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerUnexposeParameter,
                "{\"assetPath\":\"" + AssetPath + "\",\"exposedName\":\"MusicVolume\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual("MusicVolume", _ops.LastUnexposeName);
        }

        [Test]
        public void AddSnapshot_Returns200WithCopiedFrom_WhenValid()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerAddSnapshot,
                "{\"assetPath\":\"" + AssetPath + "\",\"name\":\"Paused\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"copiedFrom\":\"Snapshot\"", context.ResponseBody);
            Assert.AreEqual("Paused", _ops.LastAddSnapshotName);
        }

        [Test]
        public void RemoveSnapshot_Returns400_WhenSnapshotMissing()
        {
            // Act
            var context = Post(ApiRoutes.AudioMixerRemoveSnapshot, "{\"assetPath\":\"" + AssetPath + "\"}");

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("snapshot", context.ResponseBody);
            Assert.AreEqual(0, _ops.RemoveSnapshotCallCount);
        }
    }
}
