using Microsoft.Extensions.DependencyInjection;

namespace Dollop.API;

/// <summary>
/// Well-known connection scope IDs.
/// </summary>
public static class ConnectionScopes
{
    /// <summary>
    /// The scope for library servers, whose connections implement <c>IConnection&lt;ILibraryProvider&gt;</c>.
    /// </summary>
    public const string Library = "library";

    /// <summary>
    /// The scope for the active <see cref="Finder.IFinder"/>'s backend.
    /// </summary>
    public const string Finder = "finder";
}

/// <summary>
/// Associates a scope ID with the type of service its connections produce. Registered by
/// <see cref="ConnectionServiceCollectionExtensions.AddConnectionScope{TService}"/>.
/// </summary>
/// <param name="ID">The scope's ID, used by interfaces to pick a scope. See <see cref="ConnectionScopes"/>.</param>
/// <param name="ServiceType">The type of service that connections in this scope produce.</param>
public record ConnectionScope(string ID, Type ServiceType);

/// <summary>
/// Extension methods for registering connection scopes.
/// </summary>
public static class ConnectionServiceCollectionExtensions
{
    /// <summary>
    /// Registers a connection scope, which makes an <see cref="IConnectionManager{TService}"/> available that manages
    /// authentication against every registered <see cref="IConnection{TService}"/>. The manager is also exposed as an
    /// <see cref="IConnectionManager"/> so that interfaces can drive the authentication flow.
    /// </summary>
    /// <typeparam name="TService">The type of service that the scope's connections produce.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="id">The scope's ID. Must be unique, and is persisted to the settings file.</param>
    public static IServiceCollection AddConnectionScope<TService>(this IServiceCollection services, string id)
        => services
            .AddSingleton(new ConnectionScope(id, typeof(TService)))
            .AddSingleton<IConnectionManager>(sp => sp.GetRequiredService<IConnectionManager<TService>>());
}

/// <summary>
/// Manages authentication against the available <see cref="IConnection"/> implementations of a scope
/// and persists the active connection's credentials between sessions.
/// </summary>
public interface IConnectionManager
{
    /// <summary>
    /// The ID of the scope this manager belongs to.
    /// </summary>
    string Scope { get; }

    /// <summary>
    /// The connections available in this scope.
    /// </summary>
    IEnumerable<IConnection> Connections { get; }

    /// <summary>
    /// Indicates whether a service is currently connected.
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Raised after <see cref="LogOut"/> has cleared the stored credentials.
    /// </summary>
    event Action Disconnected;

    /// <summary>
    /// Gets the authentication methods supported by a connection.
    /// </summary>
    /// <param name="connectionID">The ID of the connection.</param>
    /// <returns>The authentication methods the connection supports.</returns>
    /// <exception cref="ArgumentException">No connection with <paramref name="connectionID"/> exists.</exception>
    IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods(string connectionID);

    /// <summary>
    /// Tries to restore a session from stored credentials. If they are present and the stored
    /// connection exists, the service is connected to and <see cref="IConnectionManager{TService}.CurrentObservable"/> sees the service.
    /// </summary>
    /// <returns><see langword="true"/> if the session was restored, otherwise <see langword="false"/>.</returns>
    Task<bool> CheckStoredAuth(CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a URL points to a server that the given connection can talk to.
    /// </summary>
    /// <param name="connectionID">The ID of the connection to check the URL with.</param>
    /// <param name="url">The server URL to check.</param>
    /// <param name="cancellationToken">A token to cancel the check.</param>
    /// <returns><see langword="true"/> if the connection accepts the URL; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException">No connection with <paramref name="connectionID"/> exists.</exception>
    Task<bool> PingURL(string connectionID, string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Authenticates against a server. On success, publishes the service to <see cref="IConnectionManager{TService}.CurrentObservable"/> and stores
    /// the credentials so the session can later be restored with <see cref="CheckStoredAuth"/>.
    /// </summary>
    /// <param name="connectionID">The ID of the connection to log in with.</param>
    /// <param name="baseUrl">The base URL of the server.</param>
    /// <param name="authMethodId">The ID of the authentication method, as returned by <see cref="GetConnectionAuthenticationMethods"/>.</param>
    /// <param name="fieldValues">The values entered for the authentication method's fields, keyed by field ID.</param>
    /// <param name="cancellationToken">A token to cancel the login.</param>
    /// <returns><see langword="true"/> if authentication succeeded; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException">No connection with <paramref name="connectionID"/> exists.</exception>
    Task<bool> LogIn(string connectionID, string baseUrl, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears the stored credentials and raises <see cref="Disconnected"/>.
    /// </summary>
    Task LogOut();
}

/// <summary>
/// Manages authentication against the registered <see cref="IConnection{TService}"/> implementations.
/// Only available for scopes registered with <see cref="ConnectionServiceCollectionExtensions.AddConnectionScope{TService}"/>.
/// </summary>
/// <typeparam name="TService">The type of service that the scope's connections produce.</typeparam>
public interface IConnectionManager<TService> : IConnectionManager
{
    /// <summary>
    /// The currently connected service, or <see langword="null"/> if not connected.
    /// </summary>
    TService? Current { get; }

    /// <summary>
    /// Emits the connected service whenever it changes. New subscribers immediately receive the current value, which
    /// is <see langword="null"/> until a service connects.
    /// </summary>
    IObservable<TService?> CurrentObservable { get; }
}
