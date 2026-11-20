namespace Dollop.API;

/// <summary>
/// Represents a type of library server, which can be used to obtain a library provider for a given URL and authentication token.
/// </summary>
public interface IConnection
{
    /// <summary>
    /// A URL that points to an icon, can be a data URL. Should be at least 32x32px.
    /// </summary>
    string Icon { get; }

    /// <summary>
    /// A unique identifier for this connection. This is used to identify the connection in places such as logs.
    /// </summary>
    string ID { get; }

    /// <summary>
    /// A human-readable name for this connection. This is shown to the user in places such as the connection setup screen.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Checks if the URL points to a valid instance of a library that this connection supports.
    /// </summary>
    /// <param name="url">The URL to check.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns><c>true</c> if the URL points to a valid instance, <c>false</c> otherwise.</returns>
    Task<bool> CheckURLAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an authentication token for the given URL and credentials.
    /// This token may later be used with <see cref="GetProviderAsync"/> to get a library provider for the given URL.
    /// </summary>
    /// <param name="url">The URL of the library to authenticate with.</param>
    /// <param name="username">The username to use for authentication.</param>
    /// <param name="password">The password to use for authentication.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>An authentication token.</returns>
    Task<string> GetAuthTokenAsync(string url, string username, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a library provider for the given URL and authentication token.
    /// The authentication token must have been obtained from <see cref="GetAuthTokenAsync"/>.
    /// </summary>
    /// <param name="url">The URL of the library to get a provider for.</param>
    /// <param name="authToken">The authentication token to use.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>A library provider.</returns>
    Task<ILibraryProvider> GetProviderAsync(string url, string authToken, CancellationToken cancellationToken = default);
}
