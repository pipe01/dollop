namespace Dollop.Utils;

public class DisposableList : IDisposable
{
    private readonly List<IDisposable> Disposables = [];
    private bool IsDisposed;

    public void Add(IDisposable disposable) => Disposables.Add(disposable);

    public void Dispose()
    {
        if (Interlocked.CompareExchange(ref IsDisposed, true, false) == false)
        {
            // Dispose in reverse addition order

            for (var i = Disposables.Count - 1; i >= 0; i--)
                Disposables[i].Dispose();
        }
    }

    public void operator +=(IDisposable disposable) => Add(disposable);
}
