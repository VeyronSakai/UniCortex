using System;
using System.Threading;
using System.Threading.Tasks;

namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Runs functions on the main thread at the next EditorApplication.update and completes the returned task with
    /// their result or exception. Can be called from any thread.
    /// </summary>
    internal interface IMainThreadDispatcher
    {
        Task<T> RunOnMainThreadAsync<T>(Func<T> func, CancellationToken cancellationToken = default);
        Task RunOnMainThreadAsync(Action action, CancellationToken cancellationToken = default);
    }
}
