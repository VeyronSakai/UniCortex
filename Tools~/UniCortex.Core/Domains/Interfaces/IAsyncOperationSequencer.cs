namespace UniCortex.Core.Domains.Interfaces;

public interface IAsyncOperationSequencer
{
    /// <summary>
    /// Runs the operation after every operation enqueued before it has finished, in the order they were enqueued.
    /// A caller cancelled while waiting still waits for the earlier operations, then throws
    /// OperationCanceledException without running its own; a failed operation does not stop the later ones.
    /// </summary>
    ValueTask<T> EnqueueAsync<T>(Func<CancellationToken, ValueTask<T>> operation,
        CancellationToken cancellationToken = default);
}
 