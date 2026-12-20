using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Linq;

namespace Dollop.Plugins.Interface.Linux;

public static class ObservableExtensions
{
    /// <summary>
    /// Emits a value immediately if none was emitted in the last <paramref name="interval"/>,
    /// otherwise holds only the latest value and emits it when the interval ends.
    /// </summary>
    public static IObservable<T> ThrottleLatest<T>(this IObservable<T> source, TimeSpan interval, IScheduler? scheduler = null)
    {
        scheduler ??= DefaultScheduler.Instance;

        return Observable.Create<T>(observer =>
        {
            var gate = new object();
            var timer = new SerialDisposable();
            var coolingDown = false;
            var hasPending = false;
            T pending = default!;

            void StartCooldown()
            {
                coolingDown = true;
                timer.Disposable = scheduler.Schedule(interval, () =>
                {
                    lock (gate)
                    {
                        if (hasPending)
                        {
                            var value = pending;
                            hasPending = false;
                            pending = default!;
                            observer.OnNext(value);
                            StartCooldown();
                        }
                        else
                        {
                            coolingDown = false;
                        }
                    }
                });
            }

            var subscription = source.Subscribe(
                value =>
                {
                    lock (gate)
                    {
                        if (coolingDown)
                        {
                            pending = value;
                            hasPending = true;
                        }
                        else
                        {
                            observer.OnNext(value);
                            StartCooldown();
                        }
                    }
                },
                error =>
                {
                    lock (gate)
                    {
                        timer.Dispose();
                        observer.OnError(error);
                    }
                },
                () =>
                {
                    lock (gate)
                    {
                        timer.Dispose();
                        if (hasPending) observer.OnNext(pending);
                        observer.OnCompleted();
                    }
                });

            return new CompositeDisposable(subscription, timer);
        });
    }
}
