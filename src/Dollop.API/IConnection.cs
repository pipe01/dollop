namespace Dollop.API;

/// <summary>
/// Represents the kind of an authentication field.
/// </summary>
public enum AuthenticationFieldKind
{
    /// <summary>
    /// Represents a field that accepts an email address.
    /// </summary>
    Email,

    /// <summary>
    /// Represents a field that accepts free form text.
    /// </summary>
    Text,

    /// <summary>
    /// Represents a field that accepts a password.
    /// </summary>
    Password,

    /// <summary>
    /// Represents a field that accepts a number.
    /// </summary>
    Number,
}

/// <summary>
/// Represents a field that is used for authenticating with a connection.
/// </summary>
/// <param name="Id">The unique identifier for the authentication field.</param>
/// <param name="Kind">The kind of the authentication field.</param>
/// <param name="Label">The human-readable label for the authentication field.</param>
/// <param name="Required">Indicates if the authentication field is required.</param>
/// <param name="Help">The help text for the authentication field, shown as a tooltip.</param>
public record AuthenticationField(string Id, AuthenticationFieldKind Kind, string Label, bool Required, string? Help = null);

/// <summary>
/// Represents a method for authenticating with a connection.
/// </summary>
/// <param name="Id">The unique identifier for the authentication method.</param>
/// <param name="Name">The human-readable name for the authentication method.</param>
/// <param name="Fields">The fields that the authentication method uses.</param>
public record ConnectionAuthenticationMethod(string Id, string Name, AuthenticationField[] Fields);

/// <summary>
/// Represents a kind of remote service that can be authenticated against, such as a type of library server.
/// Implement <see cref="IConnection{TService}"/> instead of this interface directly.
/// </summary>
public interface IConnection
{
    /// <summary>
    /// The ID of a resource registered with <see cref="IResourceManager"/> that represents an icon image. Should be at least 32x32px.
    /// </summary>
    /// <remarks>
    /// Make sure to only register the icon <b>once</b> on <see cref="IResourceManager"/> and return it many times.
    /// </remarks>
    Guid Icon { get; }

    /// <summary>
    /// A unique identifier for this connection. This is used to identify the connection in places such as logs,
    /// and is persisted to the settings file, so it must be stable.
    /// </summary>
    string ID { get; }

    /// <summary>
    /// A human-readable name for this connection. This is shown to the user in places such as the connection setup screen.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the authentication methods that this connection supports.
    /// These will be displayed to the user in the setup phase.
    /// </summary>
    IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods();

    /// <summary>
    /// Checks if the URL points to a valid instance of a service that this connection supports.
    /// </summary>
    /// <param name="url">The URL to check.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns><c>true</c> if the URL points to a valid instance, <c>false</c> otherwise.</returns>
    Task<bool> CheckURLAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an authentication token for the given URL and credentials.
    /// This token may later be used with <see cref="IConnection{TService}.ConnectAsync"/> to connect to the given URL.
    /// </summary>
    /// <param name="url">The URL of the service to authenticate with.</param>
    /// <param name="authMethodId">The ID of this authentication method as returned by <see cref="GetConnectionAuthenticationMethods"/>.</param>
    /// <param name="fieldValues">
    ///     The values for each field returned by <see cref="GetConnectionAuthenticationMethods"/>,
    ///     where each key in the dictionary coincides with the ID of an <see cref="AuthenticationField"/>.
    /// </param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>An authentication token.</returns>
    Task<string> GetAuthTokenAsync(string url, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a kind of remote service that, once authenticated against, produces a <typeparamref name="TService"/>.
/// For example, library servers implement <c>IConnection&lt;ILibraryProvider&gt;</c>.
/// </summary>
/// <typeparam name="TService">The type of the object that this connection produces.</typeparam>
public interface IConnection<TService> : IConnection
{
    /// <summary>
    /// Connects to the service at the given URL with an authentication token.
    /// The authentication token must have been obtained from <see cref="IConnection.GetAuthTokenAsync"/>.
    /// </summary>
    /// <param name="url">The URL of the service.</param>
    /// <param name="authToken">The authentication token to use.</param>
    /// <param name="cancellationToken">The cancellation token to use.</param>
    /// <returns>The connected service.</returns>
    Task<TService> ConnectAsync(string url, string authToken, CancellationToken cancellationToken = default);
}
