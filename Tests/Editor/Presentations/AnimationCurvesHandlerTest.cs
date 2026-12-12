using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Handlers.AnimationClip;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.Presentations
{
    [TestFixture]
    internal sealed class AnimationCurvesHandlerTest
    {
        private SpyAnimationClipOperations _ops;
        private RequestRouter _router;

        [SetUp]
        public void SetUp()
        {
            _ops = new SpyAnimationClipOperations();
            var handler = new AnimationCurvesHandler(
                new GetAnimationCurvesUseCase(new FakeMainThreadDispatcher(), _ops));
            _router = new RequestRouter();
            handler.Register(_router);
        }

        [Test]
        public void Handle_Returns200WithCurves_WhenValid()
        {
            // Arrange
            _ops.GetCurvesResult = new GetAnimationCurvesResponse(60f, false, 1f, new List<AnimationCurveEntry>
            {
                new AnimationCurveEntry("Root", "UnityEngine.Transform", "UnityEngine.CoreModule",
                    "m_LocalScale.x", new List<AnimationCurveKeyEntry>
                    {
                        new AnimationCurveKeyEntry(0f, 1f, 0f, 0f, "Free", "Free")
                    }, 1)
            });
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.AnimationClipCurves);
            context.SetQueryParameter(nameof(GetAnimationCurvesRequest.assetPath), "Assets/Animations/FadeIn.anim");

            // Act
            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("m_LocalScale.x", context.ResponseBody);
            Assert.AreEqual("Assets/Animations/FadeIn.anim", _ops.LastGetCurvesAssetPath);
            StringAssert.Contains("\"keyCount\":1", context.ResponseBody);
            Assert.IsNull(_ops.LastGetCurvesAnimatorRelativePath);
            Assert.IsNull(_ops.LastGetCurvesPropertyName);
            Assert.IsTrue(_ops.LastGetCurvesIncludeKeys);
        }

        [Test]
        public void Handle_WithFilters_PassesThemToOperations()
        {
            // Arrange
            _ops.GetCurvesResult = new GetAnimationCurvesResponse(60f, false, 1f, new List<AnimationCurveEntry>());
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.AnimationClipCurves);
            context.SetQueryParameter(nameof(GetAnimationCurvesRequest.assetPath), "Assets/Animations/FadeIn.anim");
            context.SetQueryParameter(nameof(GetAnimationCurvesRequest.animatorRelativePath), "");
            context.SetQueryParameter(nameof(GetAnimationCurvesRequest.propertyName), "m_LocalPosition.x");
            context.SetQueryParameter(nameof(GetAnimationCurvesRequest.includeKeys), "false");

            // Act
            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual("", _ops.LastGetCurvesAnimatorRelativePath);
            Assert.AreEqual("m_LocalPosition.x", _ops.LastGetCurvesPropertyName);
            Assert.IsFalse(_ops.LastGetCurvesIncludeKeys);
        }

        [Test]
        public void Handle_Returns400_WhenIncludeKeysIsNotBoolean()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.AnimationClipCurves);
            context.SetQueryParameter(nameof(GetAnimationCurvesRequest.assetPath), "Assets/Animations/FadeIn.anim");
            context.SetQueryParameter(nameof(GetAnimationCurvesRequest.includeKeys), "no");

            // Act
            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("includeKeys", context.ResponseBody);
            Assert.AreEqual(0, _ops.GetCurvesCallCount);
        }

        [Test]
        public void Handle_Returns400_WhenAssetPathMissing()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.AnimationClipCurves);

            // Act
            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            Assert.AreEqual(0, _ops.GetCurvesCallCount);
        }
    }
}
