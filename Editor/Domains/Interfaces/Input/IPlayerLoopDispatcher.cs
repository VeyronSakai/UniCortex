using System;
using System.Threading;
using System.Threading.Tasks;

namespace UniCortex.Editor.Domains.Interfaces
{
    /// <summary>
    /// Runs functions inside the player loop in Play Mode.
    /// Some APIs (e.g. Screen.width/height, which GraphicRaycaster uses) return Game View values only while
    /// the player loop runs; from EditorApplication.update they return the size of another view.
    /// </summary>
    internal interface IPlayerLoopDispatcher
    {
        /// <summary>
        /// Runs the function in the next frame. Must be called on the main thread.
        /// </summary>
        Task<T> RunAsync<T>(Func<T> func, CancellationToken cancellationToken = default);

        /// <summary>
        /// Runs the action in the next frame. Must be called on the main thread.
        /// </summary>
        Task RunAsync(Action action, CancellationToken cancellationToken = default);
    }
}
