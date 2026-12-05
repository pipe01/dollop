using Dollop.API;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

public class ConnectionController(IEnumerable<IConnection> Connections, IConnectionManager ConnectionManager) : IController
{
    public record Connection(string ID, string Name, string Icon);
    public Connection[] GetAvailableConnections()
    {
        return [.. Connections.Select(c => new Connection(c.ID, c.Name, c.Icon))];
    }

    public IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods(string connectionID)
        => ConnectionManager.GetConnectionAuthenticationMethods(connectionID);

    public Task<bool> PingURL(string connectionID, string url)
        => ConnectionManager.PingURL(connectionID, url);

    public Task<string?> CheckSavedAuth()
        => ConnectionManager.CheckStoredAuth();

    public Task<bool> LogIn(string connectionID, string baseUrl, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues)
        => ConnectionManager.LogIn(connectionID, baseUrl, authMethodId, fieldValues);

    public Task LogOut()
        => ConnectionManager.LogOut();
}
