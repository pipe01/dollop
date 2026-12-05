using System.Diagnostics.CodeAnalysis;
using Dollop.API;

namespace Dollop;

record ConnectionSettings(string? ID, string? BaseURL, string? AccessToken) : ISettingsObject
{
    public static string SectionName => "Connection";

    public ConnectionSettings() : this(null, null, null) { }
}

class ConnectionManager(ISettingsSection<ConnectionSettings> Settings, IEnumerable<IConnection> Connections) : IConnectionManager
{
    public event Action<ILibraryProvider>? GotProvider;
    public event Action? LoggedOut;

    private bool TryFindConnection(string id, [MaybeNullWhen(false)] out IConnection connection)
    {
        connection = Connections.FirstOrDefault(c => c.ID == id);
        return connection != null;
    }
    private IConnection GetConnection(string id)
        => TryFindConnection(id, out var connection) ? connection : throw new ArgumentException($"Unknown connection {id}", nameof(id));

    public IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods(string connectionID)
        => GetConnection(connectionID).GetConnectionAuthenticationMethods();

    public async Task<bool> PingURL(string connectionID, string url, CancellationToken cancellationToken = default)
    {
        var connection = GetConnection(connectionID);
        return await connection.CheckURLAsync(url, cancellationToken);
    }

    public async Task<string?> CheckStoredAuth()
    {
        if (Settings.Current.ID != null && Settings.Current.BaseURL != null && Settings.Current.AccessToken != null
            && TryFindConnection(Settings.Current.ID, out var connection))
        {
            var provider = await connection.GetProviderAsync(Settings.Current.BaseURL, Settings.Current.AccessToken);
            GotProvider?.Invoke(provider);

            return Settings.Current.BaseURL;
        }

        return null;
    }

    public async Task<bool> LogIn(string connectionID, string baseUrl, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues)
    {
        var connection = GetConnection(connectionID);

        var token = await connection.GetAuthTokenAsync(baseUrl, authMethodId, fieldValues);

        if (token != null)
        {
            var provider = await connection.GetProviderAsync(baseUrl, token);
            GotProvider?.Invoke(provider);

            Settings.Update(o => o with { ID = connectionID, BaseURL = baseUrl, AccessToken = token });

            return true;
        }

        return false;
    }

    public Task LogOut()
    {
        // TODO: Tell the connection to log out

        Settings.Update(o => o with { ID = null, BaseURL = null, AccessToken = null });
        LoggedOut?.Invoke();

        return Task.CompletedTask;
    }
}
