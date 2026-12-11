namespace Dollop.Utils;

public class AsyncLock
{
    private readonly SemaphoreSlim Semaphore = new(1, 1);

    public Task LockAsync(CancellationToken cancellationToken = default) => Semaphore.WaitAsync(cancellationToken);

    public async Task<IDisposable> TakeAsync(CancellationToken cancellationToken = default)
    {
        await LockAsync(cancellationToken);
        return new HeldLock(Semaphore);
    }

    public void Release() => Semaphore.Release();

    private class HeldLock(SemaphoreSlim Semaphore) : IDisposable
    {
        public void Dispose()
        {
            Semaphore.Release();
        }
    }
}
