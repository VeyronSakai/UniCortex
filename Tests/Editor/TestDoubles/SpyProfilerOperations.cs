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
        /// markerCount passed to the last <see cref="GetSummary"/> call.
        /// </summary>
        public int LastMarkerCount { get; private set; }

        /// <summary>
        /// Value returned by <see cref="GetSummary"/>.
        /// </summary>
        public GetProfilerSummaryResponse SummaryResult { get; set; } = new GetProfilerSummaryResponse();

        /// <summary>
        /// Exception thrown by <see cref="GetSummary"/> when set.
        /// </summary>
        public Exception SummaryException { get; set; }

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
        public GetProfilerSummaryResponse GetSummary(int markerCount)
        {
            Calls.Add(nameof(GetSummary));
            LastMarkerCount = markerCount;
            if (SummaryException != null)
            {
                throw SummaryException;
            }

            return SummaryResult;
        }
    }
}
