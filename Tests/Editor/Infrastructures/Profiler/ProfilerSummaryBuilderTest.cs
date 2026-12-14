using System;
using System.Linq;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Infrastructures;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class ProfilerSummaryBuilderTest
    {
        private const float Delta = 0.0001f;

        private const string ThreadName = "Main Thread";

        private static readonly ProfilerMarkerSample[] s_noSamples = Array.Empty<ProfilerMarkerSample>();

        private static readonly string[] s_noCounters = Array.Empty<string>();

        [Test]
        public void Build_WithoutFrames_Throws()
        {
            // Arrange
            var builder = new ProfilerSummaryBuilder();

            // Act
            var ex = Assert.Throws<InvalidOperationException>(() =>
                builder.Build(10, s_noCounters, 10, ThreadName, false));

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
            var summary = builder.Build(10, s_noCounters, 10, ThreadName, true);

            // Assert
            Assert.IsTrue(summary.isRecording);
            Assert.AreEqual(ThreadName, summary.threadName);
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
            var summary = builder.Build(10, s_noCounters, 10, ThreadName, false);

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
            var summary = builder.Build(10, s_noCounters, 10, ThreadName, false);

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
            var summary = builder.Build(3, s_noCounters, 10, ThreadName, false);

            // Assert
            Assert.AreEqual(new[] { "D", "B", "C" }, summary.markers.Select(m => m.name).ToArray());
        }

        [Test]
        public void Build_SummarizesCountersAsked_InTheOrderAsked()
        {
            // Arrange
            var builder = new ProfilerSummaryBuilder();
            builder.AddFrame(0, 1f, 0, s_noSamples);
            builder.AddFrame(1, 1f, 0, s_noSamples);
            builder.AddFrame(2, 1f, 0, s_noSamples);
            builder.AddCounterValue("Batches Count", "Count", 0, 4);
            builder.AddCounterValue("Batches Count", "Count", 1, 10);
            builder.AddCounterValue("Batches Count", "Count", 2, 6);
            // Added out of order: the last value is the one of the latest frame.
            builder.AddCounterValue("Total Used Memory", "Bytes", 1, 200);
            builder.AddCounterValue("Total Used Memory", "Bytes", 0, 100);
            builder.AddCounterValue("Not Asked", "Count", 0, 1);

            // Act
            var summary = builder.Build(10, new[] { "Total Used Memory", "Batches Count" }, 10, ThreadName,
                false);

            // Assert
            Assert.AreEqual(new[] { "Total Used Memory", "Batches Count" },
                summary.counters.Select(c => c.name).ToArray());
            var memory = summary.counters[0];
            Assert.AreEqual("Bytes", memory.unit);
            Assert.AreEqual(2, memory.frameCount);
            Assert.AreEqual(150, memory.average, Delta);
            Assert.AreEqual(200, memory.max, Delta);
            Assert.AreEqual(1, memory.maxFrameIndex);
            Assert.AreEqual(200, memory.last, Delta);
            var batches = summary.counters[1];
            Assert.AreEqual("Count", batches.unit);
            Assert.AreEqual(3, batches.frameCount);
            Assert.AreEqual(20.0 / 3, batches.average, Delta);
            Assert.AreEqual(10, batches.max, Delta);
            Assert.AreEqual(1, batches.maxFrameIndex);
            Assert.AreEqual(6, batches.last, Delta);
            Assert.IsTrue(builder.HasCounter("Batches Count"));
            Assert.IsFalse(builder.HasCounter("Draw Calls Count"));
        }

        [Test]
        public void Build_AddsUpSameCallStacks_MostOftenFirst_UpToCallStackCount()
        {
            // Arrange
            var builder = new ProfilerSummaryBuilder();
            builder.AddFrame(0, 1f, 0, s_noSamples);
            var enemy = new[] { Frame("Enemy.Update()", "Enemy.cs", 10) };
            var player = new[] { Frame("Player.Update()", "Player.cs", 20) };
            var spawner = new[] { Frame("Spawner.Update()", "Spawner.cs", 30) };
            builder.AddCallStackSample("GC.Alloc", enemy, 100);
            builder.AddCallStackSample("GC.Alloc", player, 1000);
            builder.AddCallStackSample("GC.Alloc", enemy, 100);
            builder.AddCallStackSample("GC.Alloc", player, 1000);
            builder.AddCallStackSample("GC.Alloc", enemy, 100);
            builder.AddCallStackSample("GC.Alloc", spawner, 10);

            // Act
            var summary = builder.Build(10, s_noCounters, 2, ThreadName, false);

            // Assert
            Assert.AreEqual(2, summary.callStacks.Length);
            Assert.AreEqual("GC.Alloc", summary.callStacks[0].marker);
            Assert.AreEqual(3, summary.callStacks[0].count);
            Assert.AreEqual(300, summary.callStacks[0].totalBytes);
            Assert.AreEqual("Enemy.Update()", summary.callStacks[0].frames.Single().method);
            Assert.AreEqual("Enemy.cs", summary.callStacks[0].frames.Single().file);
            Assert.AreEqual(10, summary.callStacks[0].frames.Single().line);
            Assert.AreEqual(2, summary.callStacks[1].count);
            Assert.AreEqual(2000, summary.callStacks[1].totalBytes);
            Assert.AreEqual("Player.Update()", summary.callStacks[1].frames.Single().method);
        }

        [Test]
        public void Build_KeepsSameMethodsUnderDifferentMarkersApart()
        {
            // Arrange
            var builder = new ProfilerSummaryBuilder();
            builder.AddFrame(0, 1f, 0, s_noSamples);
            var frames = new[] { Frame("Enemy.Update()", "Enemy.cs", 10) };
            builder.AddCallStackSample("GC.Alloc", frames, 100);
            builder.AddCallStackSample("JobHandle.Complete", frames, 0);

            // Act
            var summary = builder.Build(10, s_noCounters, 10, ThreadName, false);

            // Assert
            CollectionAssert.AreEquivalent(new[] { "GC.Alloc", "JobHandle.Complete" },
                summary.callStacks.Select(c => c.marker).ToArray());
            Assert.IsTrue(summary.callStacks.All(c => c.count == 1));
        }

        private static ProfilerStackFrame Frame(string method, string file, int line)
        {
            return new ProfilerStackFrame { method = method, file = file, line = line };
        }
    }
}
