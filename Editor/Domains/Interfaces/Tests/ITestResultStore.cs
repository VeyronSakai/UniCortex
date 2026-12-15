using System.Collections.Generic;

namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Test run state that must survive domain reloads during a run.
    /// </summary>
    internal interface ITestResultStore
    {
        /// <summary>
        /// True between MarkPending and StoreResult.
        /// </summary>
        bool IsPending { get; }

        /// <summary>
        /// Starts a run: clears the previous result and pending results.
        /// </summary>
        void MarkPending();

        /// <summary>
        /// Finishes a run with its result JSON.
        /// </summary>
        void StoreResult(string json);

        /// <summary>
        /// The last stored result JSON, or an empty string while a run is pending or before any run.
        /// </summary>
        string GetResult();

        /// <summary>
        /// Keeps the results of the tests finished so far, so that they survive a domain reload in the middle of a
        /// run.
        /// </summary>
        void SavePendingResults(IReadOnlyList<TestResultItem> results);

        IReadOnlyList<TestResultItem> LoadPendingResults();
    }
}
