namespace Dollop.API;

/// <summary>
/// Manages authentication against the available <see cref="IConnection"/> implementations
/// and persists the active connection's credentials between sessions.
/// </summary>
public interface IConnectionManager
{
    /// <summary>
    /// Raised when a library provider becomes available, either after a successful
    /// <see cref="LogIn"/> or after <see cref="CheckStoredAuth"/> restores a stored session.
    /// </summary>
    event Action<ILibraryProvider> GotProvider;

    /// <summary>
    /// Raised after <see cref="LogOut"/> has cleared the stored credentials.
    /// </summary>
    event Action LoggedOut;

    /// <summary>
    /// Gets the authentication methods supported by a connection.
    /// </summary>
    /// <param name="connectionID">The ID of the connection.</param>
    /// <returns>The authentication methods the connection supports.</returns>
    /// <exception cref="ArgumentException">No connection with <paramref name="connectionID"/> exists.</exception>
    IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods(string connectionID);

    /// <summary>
    /// Tries to restore a session from stored credentials. If they are present and the stored
    /// connection exists, a provider is created and <see cref="GotProvider"/> is raised.
    /// </summary>
    /// <returns>The base URL of the restored session, or <see langword="null"/> if there was nothing to restore.</returns>
    Task<string?> CheckStoredAuth();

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
    /// Authenticates against a server. On success, raises <see cref="GotProvider"/> and stores
    /// the credentials so the session can later be restored with <see cref="CheckStoredAuth"/>.
    /// </summary>
    /// <param name="connectionID">The ID of the connection to log in with.</param>
    /// <param name="baseUrl">The base URL of the server.</param>
    /// <param name="authMethodId">The ID of the authentication method, as returned by <see cref="GetConnectionAuthenticationMethods"/>.</param>
    /// <param name="fieldValues">The values entered for the authentication method's fields, keyed by field ID.</param>
    /// <returns><see langword="true"/> if authentication succeeded; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException">No connection with <paramref name="connectionID"/> exists.</exception>
    Task<bool> LogIn(string connectionID, string baseUrl, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues);

    /// <summary>
    /// Clears the stored credentials and raises <see cref="LoggedOut"/>.
    /// </summary>
    Task LogOut();
}
