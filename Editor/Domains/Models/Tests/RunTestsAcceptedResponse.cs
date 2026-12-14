using System;

namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// Response of POST /tests/run. The run's results are obtained from GET /tests/result.
    /// </summary>
    [Serializable]
    public class RunTestsAcceptedResponse
    {
        public bool success;

        public RunTestsAcceptedResponse(bool success)
        {
            this.success = success;
        }
    }
}
