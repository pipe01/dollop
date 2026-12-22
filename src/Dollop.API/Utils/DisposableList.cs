namespace Dollop.API.Utils;

/// <summary>
/// A list of <see cref="IDisposable"/> objects that can be disposed together.
/// </summary>
public class DisposableList : IDisposable
{
    private readonly List<IDisposable> Disposables = [];
    private bool IsDisposed;

    /// <summary>
    /// Adds a disposable to the list. The disposable will be disposed when this list is disposed.
    /// </summary>
    /// <param name="disposable">The disposable to add.</param>
    public void Add(IDisposable disposable) => Disposables.Add(disposable);

    /// <summary>
    /// Disposes all disposables in the list. This method is idempotent and can be called multiple times safely.
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.CompareExchange(ref IsDisposed, true, false) == false)
        {
            // Dispose in reverse addition order

            for (var i = Disposables.Count - 1; i >= 0; i--)
                Disposables[i].Dispose();
        }
    }

    /// <summary>
    /// Adds a disposable to the list. The disposable will be disposed when this list is disposed.
    /// </summary>
    /// <param name="disposable">The disposable to add.</param>
    public void operator +=(IDisposable disposable) => Add(disposable);
}
