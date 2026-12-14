using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Domains.Interfaces
{
    internal interface ITestRunner
    {
        /// <summary>
        /// Starts a test run and returns once it has started. The results are stored in ITestResultStore when it
        /// finishes.
        /// </summary>
        Task StartAsync(RunTestsRequest request, CancellationToken cancellationToken);
    }
}
