namespace Dollop.API.Utils;

/// <summary>
/// A simple async lock implementation that allows asynchronous code to acquire a lock without blocking threads.
/// </summary>
public class AsyncLock
{
    private readonly SemaphoreSlim Semaphore = new(1, 1);

    /// <summary>
    /// Acquires the lock asynchronously. The lock must be released by calling <see cref="Release"/>.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use for the operation.</param>
    public Task LockAsync(CancellationToken cancellationToken = default) => Semaphore.WaitAsync(cancellationToken);

    /// <summary>
    /// Acquires the lock asynchronously and returns an <see cref="IDisposable"/> that will release the lock when disposed.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token to use for the operation.</param>
    /// <returns>An <see cref="IDisposable"/> that will release the lock when disposed.</returns>
    public async Task<IDisposable> TakeAsync(CancellationToken cancellationToken = default)
    {
        await LockAsync(cancellationToken);
        return new HeldLock(Semaphore);
    }

    /// <summary>
    /// Releases the lock. This method should be called after a successful call to <see cref="LockAsync"/>.
    /// </summary>
    public void Release() => Semaphore.Release();

    private class HeldLock(SemaphoreSlim Semaphore) : IDisposable
    {
        public void Dispose()
        {
            Semaphore.Release();
        }
    }
}
