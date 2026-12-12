using System;
using System.Collections.Generic;
using System.Linq;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Infrastructures
{
    /// <summary>
    /// Adds up the frames read from the Profiler into a <see cref="GetProfilerSummaryResponse"/>.
    /// Kept apart from the Profiler APIs so that the arithmetic can be tested without recording.
    /// </summary>
    internal sealed class ProfilerSummaryBuilder
    {
        /// <summary>
        /// Error message when there is no frame to summarize or save.
        /// </summary>
        public const string NoFramesMessage =
            "No frames are recorded in the Profiler. Record some with start_profiler_recording first.";

        private readonly List<FrameStats> _frames = new List<FrameStats>();
        private readonly Dictionary<string, MarkerTotals> _markers = new Dictionary<string, MarkerTotals>();

        /// <summary>
        /// Self time of each marker in the frame being added. Reused across frames.
        /// </summary>
        private readonly Dictionary<string, float> _frameSelfTimes = new Dictionary<string, float>();

        /// <summary>
        /// Adds a frame. samples can hold the same marker more than once (under different parents); their self
        /// times are added up within the frame for <see cref="ProfilerMarkerEntry.selfTimeMaxMs"/>.
        /// </summary>
        public void AddFrame(int frameIndex, float cpuFrameTimeMs, long gcAllocBytes,
            IReadOnlyList<ProfilerMarkerSample> samples)
        {
            _frames.Add(new FrameStats(frameIndex, cpuFrameTimeMs, gcAllocBytes));

            _frameSelfTimes.Clear();
            foreach (var sample in samples)
            {
                if (!_markers.TryGetValue(sample.Name, out var totals))
                {
                    totals = new MarkerTotals();
                    _markers.Add(sample.Name, totals);
                }

                totals.SelfTimeTotalMs += sample.SelfTimeMs;
                totals.Calls += sample.Calls;

                _frameSelfTimes.TryGetValue(sample.Name, out var frameSelfTimeMs);
                _frameSelfTimes[sample.Name] = frameSelfTimeMs + sample.SelfTimeMs;
            }

            foreach (var pair in _frameSelfTimes)
            {
                var totals = _markers[pair.Key];
                totals.SelfTimeMaxMs = Math.Max(totals.SelfTimeMaxMs, pair.Value);
            }
        }

        /// <summary>
        /// Builds the summary of the frames added, listing up to markerCount markers with the most self time.
        /// </summary>
        /// <exception cref="InvalidOperationException">No frame was added.</exception>
        public GetProfilerSummaryResponse Build(int markerCount, bool isRecording)
        {
            if (_frames.Count == 0)
            {
                throw new InvalidOperationException(NoFramesMessage);
            }

            var slowest = _frames[0];
            var largestGcAlloc = _frames[0];
            var cpuFrameTimeTotalMs = 0d;
            var gcAllocTotalBytes = 0L;
            foreach (var frame in _frames)
            {
                cpuFrameTimeTotalMs += frame.CpuFrameTimeMs;
                gcAllocTotalBytes += frame.GcAllocBytes;
                if (frame.CpuFrameTimeMs > slowest.CpuFrameTimeMs)
                {
                    slowest = frame;
                }

                if (frame.GcAllocBytes > largestGcAlloc.GcAllocBytes)
                {
                    largestGcAlloc = frame;
                }
            }

            var frameCount = _frames.Count;
            var markers = _markers
                .OrderByDescending(pair => pair.Value.SelfTimeTotalMs)
                .ThenBy(pair => pair.Key, StringComparer.Ordinal)
                .Take(markerCount)
                .Select(pair => new ProfilerMarkerEntry
                {
                    name = pair.Key,
                    selfTimeTotalMs = pair.Value.SelfTimeTotalMs,
                    selfTimePerFrameMs = pair.Value.SelfTimeTotalMs / frameCount,
                    selfTimeMaxMs = pair.Value.SelfTimeMaxMs,
                    calls = pair.Value.Calls
                })
                .ToArray();

            return new GetProfilerSummaryResponse
            {
                isRecording = isRecording,
                firstFrameIndex = _frames.Min(frame => frame.FrameIndex),
                lastFrameIndex = _frames.Max(frame => frame.FrameIndex),
                frameCount = frameCount,
                cpuFrameTimeAverageMs = (float)(cpuFrameTimeTotalMs / frameCount),
                cpuFrameTimeP95Ms = GetCpuFrameTimeP95Ms(),
                cpuFrameTimeMaxMs = slowest.CpuFrameTimeMs,
                slowestFrameIndex = slowest.FrameIndex,
                gcAllocAverageBytes = gcAllocTotalBytes / frameCount,
                gcAllocMaxBytes = largestGcAlloc.GcAllocBytes,
                gcAllocMaxFrameIndex = largestGcAlloc.FrameIndex,
                markers = markers
            };
        }

        /// <summary>
        /// 95th percentile by the nearest-rank method: the smallest frame time that at least 95% of the frames
        /// do not exceed.
        /// </summary>
        private float GetCpuFrameTimeP95Ms()
        {
            var sorted = _frames.Select(frame => frame.CpuFrameTimeMs).OrderBy(time => time).ToArray();
            var rank = (int)Math.Ceiling(0.95 * sorted.Length);
            return sorted[rank - 1];
        }

        private readonly struct FrameStats
        {
            public readonly int FrameIndex;
            public readonly float CpuFrameTimeMs;
            public readonly long GcAllocBytes;

            public FrameStats(int frameIndex, float cpuFrameTimeMs, long gcAllocBytes)
            {
                FrameIndex = frameIndex;
                CpuFrameTimeMs = cpuFrameTimeMs;
                GcAllocBytes = gcAllocBytes;
            }
        }

        private sealed class MarkerTotals
        {
            public float SelfTimeTotalMs;
            public float SelfTimeMaxMs;
            public int Calls;
        }
    }
}
