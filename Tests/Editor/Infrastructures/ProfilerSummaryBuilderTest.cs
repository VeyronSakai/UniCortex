using System;
using System.Linq;
using NUnit.Framework;
using UniCortex.Editor.Infrastructures;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class ProfilerSummaryBuilderTest
    {
        private const float Delta = 0.0001f;

        private static readonly ProfilerMarkerSample[] s_noSamples = Array.Empty<ProfilerMarkerSample>();

        [Test]
        public void Build_WithoutFrames_Throws()
        {
            // Arrange
            var builder = new ProfilerSummaryBuilder();

            // Act
            var ex = Assert.Throws<InvalidOperationException>(() => builder.Build(10, false));

            // Assert
            Assert.AreEqual(ProfilerSummaryBuilder.NoFramesMessage, ex.Message);
        }

        [Test]
        public void Build_ReturnsFrameRangeAndCpuFrameTimes()
        {
            // Arrange
            var builder = new ProfilerSummaryBuilder();
            // 20 frames from index 100 taking 1 ms to 20 ms, with the slowest one (frame 105) in the middle.
            for (var i = 0; i < 20; i++)
            {
                var frameTimeMs = i == 5 ? 20f : i < 5 ? i + 1 : i;
                builder.AddFrame(100 + i, frameTimeMs, 0, s_noSamples);
            }

            // Act
            var summary = builder.Build(10, true);

            // Assert
            Assert.IsTrue(summary.isRecording);
            Assert.AreEqual(100, summary.firstFrameIndex);
            Assert.AreEqual(119, summary.lastFrameIndex);
            Assert.AreEqual(20, summary.frameCount);
            Assert.AreEqual(10.5f, summary.cpuFrameTimeAverageMs, Delta);
            // Nearest rank: the 19th of the 20 sorted frame times.
            Assert.AreEqual(19f, summary.cpuFrameTimeP95Ms, Delta);
            Assert.AreEqual(20f, summary.cpuFrameTimeMaxMs, Delta);
            Assert.AreEqual(105, summary.slowestFrameIndex);
        }

        [Test]
        public void Build_ReturnsGcAllocAverageAndLargestFrame()
        {
            // Arrange
            var builder = new ProfilerSummaryBuilder();
            builder.AddFrame(0, 1f, 100, s_noSamples);
            builder.AddFrame(1, 1f, 2048, s_noSamples);
            builder.AddFrame(2, 1f, 0, s_noSamples);

            // Act
            var summary = builder.Build(10, false);

            // Assert
            Assert.AreEqual(716, summary.gcAllocAverageBytes);
            Assert.AreEqual(2048, summary.gcAllocMaxBytes);
            Assert.AreEqual(1, summary.gcAllocMaxFrameIndex);
        }

        [Test]
        public void Build_AddsUpMarkersOverParentsAndFrames()
        {
            // Arrange
            var builder = new ProfilerSummaryBuilder();
            // GC.Alloc appears under two parents in frame 0, so its self time in that frame is 1.5 ms.
            builder.AddFrame(0, 5f, 0, new[]
            {
                new ProfilerMarkerSample("GC.Alloc", 1.0f, 1),
                new ProfilerMarkerSample("Camera.Render", 2.0f, 1),
                new ProfilerMarkerSample("GC.Alloc", 0.5f, 2)
            });
            builder.AddFrame(1, 5f, 0, new[]
            {
                new ProfilerMarkerSample("GC.Alloc", 1.2f, 1)
            });

            // Act
            var summary = builder.Build(10, false);

            // Assert
            Assert.AreEqual(new[] { "GC.Alloc", "Camera.Render" }, summary.markers.Select(m => m.name).ToArray());
            var gcAlloc = summary.markers[0];
            Assert.AreEqual(2.7f, gcAlloc.selfTimeTotalMs, Delta);
            Assert.AreEqual(1.35f, gcAlloc.selfTimePerFrameMs, Delta);
            Assert.AreEqual(1.5f, gcAlloc.selfTimeMaxMs, Delta);
            Assert.AreEqual(4, gcAlloc.calls);
            var cameraRender = summary.markers[1];
            Assert.AreEqual(2.0f, cameraRender.selfTimeTotalMs, Delta);
            Assert.AreEqual(1.0f, cameraRender.selfTimePerFrameMs, Delta);
            Assert.AreEqual(2.0f, cameraRender.selfTimeMaxMs, Delta);
            Assert.AreEqual(1, cameraRender.calls);
        }

        [Test]
        public void Build_ListsUpToMarkerCount_LongestFirst_ThenByName()
        {
            // Arrange
            var builder = new ProfilerSummaryBuilder();
            builder.AddFrame(0, 5f, 0, new[]
            {
                new ProfilerMarkerSample("C", 1.0f, 1),
                new ProfilerMarkerSample("B", 1.0f, 1),
                new ProfilerMarkerSample("A", 0.5f, 1),
                new ProfilerMarkerSample("D", 3.0f, 1)
            });

            // Act
            var summary = builder.Build(3, false);

            // Assert
            Assert.AreEqual(new[] { "D", "B", "C" }, summary.markers.Select(m => m.name).ToArray());
        }
    }
}
