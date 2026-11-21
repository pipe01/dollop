using System.Diagnostics.CodeAnalysis;
using Dollop.API;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

public record ConnectionOptions(string? ID, string? BaseURL, string? AccessToken)
{
    public ConnectionOptions() : this(null, null, null) { }
}

public class ConnectionController(IEnumerable<IConnection> Connections, ISettingsSection<ConnectionOptions> Options, ILibrary Library) : IController
{
    public record Connection(string ID, string Name, string Icon);
    public Connection[] GetAvailableConnections()
    {
        return [.. Connections.Select(c => new Connection(c.ID, c.Name, c.Icon))];
    }

    private bool TryFindConnection(string id, [NotNullWhen(true)] out IConnection? connection)
    {
        connection = Connections.FirstOrDefault(c => c.ID == id);
        return connection != null;
    }

    private IConnection GetConnection(string id)
        => TryFindConnection(id, out var connection) ? connection : throw new ArgumentException($"Unknown connection {id}", nameof(id));

    public IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods(string connectionID)
        => GetConnection(connectionID).GetConnectionAuthenticationMethods();

    public async Task<bool> PingURL(string connectionID, string url)
    {
        var connection = GetConnection(connectionID);
        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        return await connection.CheckURLAsync(url, cts.Token);
    }

    public async Task<string?> CheckSavedAuth()
    {
        if (Options.Current.ID != null && Options.Current.BaseURL != null && Options.Current.AccessToken != null
            && TryFindConnection(Options.Current.ID, out var connection))
        {
            var provider = await connection.GetProviderAsync(Options.Current.BaseURL, Options.Current.AccessToken);
            Library.Provider = provider;

            return Options.Current.BaseURL;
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
            Library.Provider = provider;

            Options.Update(o => o with { ID = connectionID, BaseURL = baseUrl, AccessToken = token });

            return true;
        }

        return false;
    }

    public void LogOut()
    {
        Options.Update(o => o with { ID = null, BaseURL = null, AccessToken = null });
        Library.Provider = null;
    }
}
