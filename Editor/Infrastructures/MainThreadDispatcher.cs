using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class MainThreadDispatcher : IMainThreadDispatcher
    {
        private readonly ConcurrentQueue<Action> _queue = new();

        /// <summary>
        /// Runs the queued functions. Registered to EditorApplication.update by EntryPoint.
        /// </summary>
        internal void OnUpdate()
        {
            while (_queue.TryDequeue(out var action))
            {
                action();
            }
        }

        public Task<T> RunOnMainThreadAsync<T>(Func<T> func, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return Task.FromCanceled<T>(cancellationToken);
            }

            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            var registration = cancellationToken.Register(() => tcs.TrySetCanceled(cancellationToken));
            _queue.Enqueue(() =>
            {
                try
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        tcs.TrySetCanceled(cancellationToken);
                        return;
                    }

                    tcs.TrySetResult(func());
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
                finally
                {
                    // The token lives as long as the HTTP server, so a registration left on it would keep the task
                    // and its result (e.g. a captured image) until the next domain reload.
                    registration.Dispose();
                }
            });
            return tcs.Task;
        }

        public Task RunOnMainThreadAsync(Action action, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return Task.FromCanceled(cancellationToken);
            }

            var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var registration = cancellationToken.Register(() => tcs.TrySetCanceled(cancellationToken));
            _queue.Enqueue(() =>
            {
                try
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        tcs.TrySetCanceled(cancellationToken);
                        return;
                    }

                    action();
                    tcs.TrySetResult(true);
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
                finally
                {
                    // See RunOnMainThreadAsync<T>.
                    registration.Dispose();
                }
            });

            return tcs.Task;
        }
    }
}
