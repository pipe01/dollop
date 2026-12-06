using Dollop.API;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

public class ConnectionController(IEnumerable<IConnectionManager> Managers) : IController
{
    private IConnectionManager GetManager(string scope)
        => Managers.FirstOrDefault(m => m.Scope == scope) ?? throw new ArgumentException($"Unknown connection scope {scope}", nameof(scope));

    public record Connection(string ID, string Name, Guid Icon);
    public Connection[] GetAvailableConnections(string scope)
    {
        return [.. GetManager(scope).Connections.Select(c => new Connection(c.ID, c.Name, c.Icon))];
    }

    public IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods(string scope, string connectionID)
        => GetManager(scope).GetConnectionAuthenticationMethods(connectionID);

    public Task<bool> PingURL(string scope, string connectionID, string url, CancellationToken cancellationToken = default)
        => GetManager(scope).PingURL(connectionID, url, cancellationToken);

    public async Task<bool> CheckSavedAuth(string scope, CancellationToken cancellationToken = default)
    {
        var man = GetManager(scope);
        return man.IsConnected || await man.CheckStoredAuth(cancellationToken);
    }

    public Task<bool> LogIn(string scope, string connectionID, string baseUrl, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues, CancellationToken cancellationToken = default)
        => GetManager(scope).LogIn(connectionID, baseUrl, authMethodId, fieldValues, cancellationToken);

    public Task LogOut(string scope)
        => GetManager(scope).LogOut();
}
