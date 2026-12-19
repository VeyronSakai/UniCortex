using System;
using System.Collections.Generic;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Tests.TestDoubles
{
    internal sealed class SpyProfilerOperations : IProfilerOperations
    {
        /// <summary>
        /// Names of the methods called, in order.
        /// </summary>
        public List<string> Calls { get; } = new List<string>();

        /// <summary>
        /// Value returned by <see cref="StartRecording"/>.
        /// </summary>
        public string StartResult { get; set; } = ProfilerTargets.PlayMode;

        /// <summary>
        /// Exception thrown by <see cref="StartRecording"/> when set.
        /// </summary>
        public Exception StartException { get; set; }

        /// <summary>
        /// Path passed to the last <see cref="SaveRecordedFrames"/> call.
        /// </summary>
        public string LastSavePath { get; private set; }

        /// <summary>
        /// Value returned by <see cref="SaveRecordedFrames"/>.
        /// </summary>
        public string SaveResult { get; set; } = "/project/capture.data";

        /// <summary>
        /// Exception thrown by <see cref="SaveRecordedFrames"/> when set.
        /// </summary>
        public Exception SaveException { get; set; }

        /// <summary>
        /// Exception thrown by <see cref="ResolveSavePath"/> when set.
        /// </summary>
        public Exception ResolveException { get; set; }

        /// <summary>
        /// markerCount passed to the last <see cref="GetSummary"/> call.
        /// </summary>
        public int LastMarkerCount { get; private set; }

        /// <summary>
        /// threadName passed to the last <see cref="GetSummary"/> call.
        /// </summary>
        public string LastThreadName { get; private set; }

        /// <summary>
        /// counterNames passed to the last <see cref="GetSummary"/> call.
        /// </summary>
        public IReadOnlyList<string> LastCounterNames { get; private set; }

        /// <summary>
        /// callStackCount passed to the last <see cref="GetSummary"/> call.
        /// </summary>
        public int LastCallStackCount { get; private set; }

        /// <summary>
        /// Value returned by <see cref="GetSummary"/>.
        /// </summary>
        public GetProfilerSummaryResponse SummaryResult { get; set; } = new GetProfilerSummaryResponse();

        /// <summary>
        /// Exception thrown by <see cref="GetSummary"/> when set.
        /// </summary>
        public Exception SummaryException { get; set; }

        /// <summary>
        /// Value returned by <see cref="GetSettings"/>.
        /// </summary>
        public GetProfilerSettingsResponse SettingsResult { get; set; } = new GetProfilerSettingsResponse();

        /// <summary>
        /// deepProfiling passed to the last <see cref="ApplySettings"/> call.
        /// </summary>
        public bool? LastDeepProfiling { get; private set; }

        /// <summary>
        /// callStacks passed to the last <see cref="ApplySettings"/> call.
        /// </summary>
        public IReadOnlyList<string> LastCallStacks { get; private set; }

        /// <summary>
        /// activateModules passed to the last <see cref="ApplySettings"/> call.
        /// </summary>
        public IReadOnlyList<string> LastActivateModules { get; private set; }

        /// <summary>
        /// deactivateModules passed to the last <see cref="ApplySettings"/> call.
        /// </summary>
        public IReadOnlyList<string> LastDeactivateModules { get; private set; }

        /// <summary>
        /// Value returned by <see cref="ApplySettings"/>: whether scripts must be reloaded.
        /// </summary>
        public bool ApplyResult { get; set; }

        /// <summary>
        /// Exception thrown by <see cref="ApplySettings"/> when set.
        /// </summary>
        public Exception ApplyException { get; set; }

        /// <inheritdoc />
        public string StartRecording()
        {
            Calls.Add(nameof(StartRecording));
            if (StartException != null)
            {
                throw StartException;
            }

            return StartResult;
        }

        /// <inheritdoc />
        public void StopRecording()
        {
            Calls.Add(nameof(StopRecording));
        }

        /// <inheritdoc />
        public string ResolveSavePath(string path)
        {
            Calls.Add(nameof(ResolveSavePath));
            if (ResolveException != null)
            {
                throw ResolveException;
            }

            return path;
        }

        /// <inheritdoc />
        public string SaveRecordedFrames(string path)
        {
            Calls.Add(nameof(SaveRecordedFrames));
            LastSavePath = path;
            if (SaveException != null)
            {
                throw SaveException;
            }

            return SaveResult;
        }

        /// <inheritdoc />
        public GetProfilerSummaryResponse GetSummary(int markerCount, string threadName,
            IReadOnlyList<string> counterNames, int callStackCount)
        {
            Calls.Add(nameof(GetSummary));
            LastMarkerCount = markerCount;
            LastThreadName = threadName;
            LastCounterNames = counterNames;
            LastCallStackCount = callStackCount;
            if (SummaryException != null)
            {
                throw SummaryException;
            }

            return SummaryResult;
        }

        /// <inheritdoc />
        public GetProfilerSettingsResponse GetSettings()
        {
            Calls.Add(nameof(GetSettings));
            return SettingsResult;
        }

        /// <inheritdoc />
        public bool ApplySettings(bool? deepProfiling, IReadOnlyList<string> callStacks,
            IReadOnlyList<string> activateModules, IReadOnlyList<string> deactivateModules)
        {
            Calls.Add(nameof(ApplySettings));
            LastDeepProfiling = deepProfiling;
            LastCallStacks = callStacks;
            LastActivateModules = activateModules;
            LastDeactivateModules = deactivateModules;
            if (ApplyException != null)
            {
                throw ApplyException;
            }

            return ApplyResult;
        }
    }
}
