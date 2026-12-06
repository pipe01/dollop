using Dollop.API;
using Dollop.API.Finder;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Finder.Lidarr;

class LidarrConnection(ILogger<LidarrConnection> Logger, ILibrary Library, IResourceManager ResourceManager) : IConnection<IFinder>
{
    private static readonly HttpClient Http = new();

    public string ID => "lidarr";
    public string Name => "Lidarr";
    public Guid Icon { get; } = ResourceManager.Register("image/svg+xml", "lidarr.svg");

    private const string AuthMethodApiKey = "api-key";
    private const string AuthFieldApiKey = "apiKey";

    public IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods() =>
        [new(AuthMethodApiKey, "API key", [new(AuthFieldApiKey, AuthenticationFieldKind.Password, "API key", true)])];

    public async Task<bool> CheckURLAsync(string url, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Checking Lidarr server at {URL}", url);

        try
        {
            // Unauthenticated endpoint that every *arr app exposes
            using var response = await Http.GetAsync(url.TrimEnd('/') + "/ping", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception e)
        {
            Logger.LogDebug(e, "Failed to check URL {URL}", url);
            return false;
        }
    }

    public async Task<string> GetAuthTokenAsync(string url, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues, CancellationToken cancellationToken = default)
    {
        if (authMethodId != AuthMethodApiKey)
            throw new InvalidAuthMethodException(authMethodId);

        if (!fieldValues.TryGetValue(AuthFieldApiKey, out var apiKey) || string.IsNullOrWhiteSpace(apiKey))
            throw new MissingAuthFieldException(AuthFieldApiKey);

        // The API key is the token, so just check that it works
        await new LidarrApiClient(Http, url, apiKey).GetSystemStatus(cancellationToken);

        return apiKey;
    }

    public async Task<IFinder> ConnectAsync(string url, string authToken, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Connecting to Lidarr server at {URL}", url);

        var client = new LidarrApiClient(Http, url, authToken);
        await client.GetSystemStatus(cancellationToken);

        return client;
    }
}
