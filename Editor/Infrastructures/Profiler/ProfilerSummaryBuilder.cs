using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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

        private readonly Dictionary<string, CounterTotals> _counters = new Dictionary<string, CounterTotals>();

        /// <summary>
        /// Call stacks keyed by their marker and methods, so that samples with the same call stack add up.
        /// </summary>
        private readonly Dictionary<string, CallStackTotals> _callStacks = new Dictionary<string, CallStackTotals>();

        private readonly StringBuilder _keyBuilder = new StringBuilder();

        /// <summary>
        /// Adds a frame. samples can hold the same marker more than once (under different parents); their self
        /// times are added up within the frame for <see cref="ProfilerMarkerEntry.selfTimeMaxMs"/>.
        /// </summary>
        public void AddFrame(int frameIndex, float cpuFrameTimeMs, long gcAllocBytes,
            IReadOnlyList<ProfilerMarkerSample> samples)
        {
            _frames.Add(new FrameStats(frameIndex, cpuFrameTimeMs, gcAllocBytes));

            _frameSelfTimes.Clear();

            // By index: foreach over the interface would allocate an enumerator for every frame.
            for (var i = 0; i < samples.Count; i++)
            {
                var sample = samples[i];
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
        /// Adds the value a counter has in a frame. unit is kept from the first value added.
        /// </summary>
        public void AddCounterValue(string name, string unit, int frameIndex, double value)
        {
            if (!_counters.TryGetValue(name, out var totals))
            {
                totals = new CounterTotals(unit, frameIndex, value);
                _counters.Add(name, totals);
            }

            totals.Sum += value;
            totals.FrameCount++;
            if (value > totals.Max)
            {
                totals.Max = value;
                totals.MaxFrameIndex = frameIndex;
            }

            // Frames can be added in any order, so the last value is the one of the latest frame.
            if (frameIndex >= totals.LastFrameIndex)
            {
                totals.Last = value;
                totals.LastFrameIndex = frameIndex;
            }
        }

        /// <summary>
        /// Whether a value of the counter was added.
        /// </summary>
        public bool HasCounter(string name)
        {
            return _counters.ContainsKey(name);
        }

        /// <summary>
        /// Adds a sample recorded with a call stack. bytes is what the sample allocated, or 0.
        /// </summary>
        public void AddCallStackSample(string marker, IReadOnlyList<ProfilerStackFrame> frames, long bytes)
        {
            _keyBuilder.Clear().Append(marker);

            // By index: foreach over the interface would allocate an enumerator for every sample.
            for (var i = 0; i < frames.Count; i++)
            {
                var frame = frames[i];
                _keyBuilder.Append('\n').Append(frame.method).Append('\t').Append(frame.file).Append('\t')
                    .Append(frame.line);
            }

            var key = _keyBuilder.ToString();
            if (!_callStacks.TryGetValue(key, out var totals))
            {
                totals = new CallStackTotals(marker, frames.ToArray());
                _callStacks.Add(key, totals);
            }

            totals.Count++;
            totals.TotalBytes += bytes;
        }

        /// <summary>
        /// Builds the summary of the frames added: up to markerCount markers with the most self time, the counters
        /// named in counterNames that have values, and up to callStackCount call stacks recorded most often.
        /// </summary>
        /// <exception cref="InvalidOperationException">No frame was added.</exception>
        public GetProfilerSummaryResponse Build(int markerCount, IReadOnlyList<string> counterNames,
            int callStackCount, string threadName, bool isRecording)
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

            var counters = counterNames
                .Where(name => _counters.ContainsKey(name))
                .Select(name => _counters[name].ToEntry(name))
                .ToArray();

            var callStacks = _callStacks
                .OrderByDescending(pair => pair.Value.Count)
                .ThenByDescending(pair => pair.Value.TotalBytes)
                .ThenBy(pair => pair.Key, StringComparer.Ordinal)
                .Take(callStackCount)
                .Select(pair => new ProfilerCallStackEntry
                {
                    marker = pair.Value.Marker,
                    count = pair.Value.Count,
                    totalBytes = pair.Value.TotalBytes,
                    frames = pair.Value.Frames
                })
                .ToArray();

            return new GetProfilerSummaryResponse
            {
                isRecording = isRecording,
                threadName = threadName,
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
                markers = markers,
                counters = counters,
                callStacks = callStacks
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

        private sealed class CounterTotals
        {
            public readonly string Unit;
            public double Sum;
            public int FrameCount;
            public double Max;
            public int MaxFrameIndex;
            public double Last;
            public int LastFrameIndex;

            public CounterTotals(string unit, int frameIndex, double value)
            {
                Unit = unit;
                Max = value;
                MaxFrameIndex = frameIndex;
                Last = value;
                LastFrameIndex = frameIndex;
            }

            public ProfilerCounterEntry ToEntry(string name)
            {
                return new ProfilerCounterEntry
                {
                    name = name,
                    unit = Unit,
                    frameCount = FrameCount,
                    average = Sum / FrameCount,
                    max = Max,
                    maxFrameIndex = MaxFrameIndex,
                    last = Last
                };
            }
        }

        private sealed class CallStackTotals
        {
            public readonly string Marker;
            public readonly ProfilerStackFrame[] Frames;
            public int Count;
            public long TotalBytes;

            public CallStackTotals(string marker, ProfilerStackFrame[] frames)
            {
                Marker = marker;
                Frames = frames;
            }
        }
    }
}
