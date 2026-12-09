using System.Diagnostics.CodeAnalysis;
using System.Reactive.Subjects;
using System.Text.Json;
using Dollop.API;

namespace Dollop;

record ConnectionSettings(string? ID, string? BaseURL, string? AccessToken);

class ConnectionManager<TService> : IConnectionManager<TService>
{
    public event Action? Disconnected;

    public string Scope { get; }
    public TService? Current { get; private set; }

    IObservable<TService?> IConnectionManager<TService>.CurrentObservable => CurrentObservable;
    private readonly BehaviorSubject<TService?> CurrentObservable = new(default);

    public bool IsConnected => Current != null;

    private readonly ISettingsFile SettingsFile;
    private readonly IConnection<TService>[] connections;
    private readonly string SectionName;

    public IEnumerable<IConnection> Connections => connections;

    public ConnectionManager(ISettingsFile settingsFile, IEnumerable<IConnection<TService>> connections, IEnumerable<ConnectionScope> scopes)
    {
        SettingsFile = settingsFile;
        this.connections = [.. connections];

        Scope = scopes.SingleOrDefault(s => s.ServiceType == typeof(TService))?.ID
            ?? throw new InvalidOperationException($"No connection scope registered for {typeof(TService).Name}, call AddConnectionScope<{typeof(TService).Name}>() first");

        SectionName = $"Connection:{Scope}";
    }

    private ConnectionSettings Settings
    {
        get => SettingsFile.GetSection(SectionName).Deserialize<ConnectionSettings>() ?? new(null, null, null);
        set => SettingsFile.WriteSection(SectionName, value);
    }

    private bool TryFindConnection(string id, [MaybeNullWhen(false)] out IConnection<TService> connection)
    {
        connection = connections.FirstOrDefault(c => c.ID == id);
        return connection != null;
    }
    private IConnection<TService> GetConnection(string id)
        => TryFindConnection(id, out var connection) ? connection : throw new ArgumentException($"Unknown connection {id} in scope {Scope}", nameof(id));

    public IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods(string connectionID)
        => GetConnection(connectionID).GetConnectionAuthenticationMethods();

    public Task<bool> PingURL(string connectionID, string url, CancellationToken cancellationToken = default)
        => GetConnection(connectionID).CheckURLAsync(url, cancellationToken);

    public async Task<bool> CheckStoredAuth(CancellationToken cancellationToken = default)
    {
        var settings = Settings;

        if (settings.ID != null && settings.BaseURL != null && settings.AccessToken != null
            && TryFindConnection(settings.ID, out var connection))
        {
            var service = await connection.ConnectAsync(settings.BaseURL, settings.AccessToken, cancellationToken);
            SetCurrent(service);

            return true;
        }

        return false;
    }

    public async Task<bool> LogIn(string connectionID, string baseUrl, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues, CancellationToken cancellationToken = default)
    {
        var connection = GetConnection(connectionID);

        var token = await connection.GetAuthTokenAsync(baseUrl, authMethodId, fieldValues, cancellationToken);

        if (token != null)
        {
            var service = await connection.ConnectAsync(baseUrl, token, cancellationToken);
            SetCurrent(service);

            Settings = new(connectionID, baseUrl, token);

            return true;
        }

        return false;
    }

    public Task LogOut()
    {
        // TODO: Tell the connection to log out

        if (Current is IDisposable disposable)
            disposable.Dispose();

        Settings = new(null, null, null);
        Current = default;
        Disconnected?.Invoke();

        return Task.CompletedTask;
    }

    private void SetCurrent(TService service)
    {
        if (Current is IDisposable disposable && !ReferenceEquals(Current, service))
            disposable.Dispose();

        Current = service;
        CurrentObservable.OnNext(service);
    }
}
