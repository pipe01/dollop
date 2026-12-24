namespace Dollop.API;

/// <summary>
/// A loop that must own the process main thread, e.g. a native UI message loop that some platforms
/// only allow on the main thread.
///
/// <para>
/// When one is registered, the host is started in the background and <see cref="Run"/> is called on the main thread.
/// At most one may be registered.
/// </para>
/// </summary>
public interface IMainThreadLoop
{
    /// <summary>
    /// Runs the loop on the main thread after the host has started. It must return once <paramref name="stoppingToken"/>
    /// is canceled, the application stops when it returns.
    /// </summary>
    /// <param name="stoppingToken">Canceled when the application is stopping.</param>
    void Run(CancellationToken stoppingToken);
}
