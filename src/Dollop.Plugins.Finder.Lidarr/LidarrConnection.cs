using Dollop.API;
using Dollop.API.Finder;
using Lidarr.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace Dollop.Plugins.Finder.Lidarr;

class LidarrConnection(ILogger<LidarrConnection> Logger, ILibrary Library, IResourceManager ResourceManager, ILoggerFactory LoggerFactory) : IConnection<IFinder>
{
    private static readonly HttpClient Http = new();

    public string ID => "lidarr";
    public string Name => "Lidarr";
    public Guid Icon { get; } = ResourceManager.Register("image/svg+xml", "lidarr.svg");

    private const string AuthMethodApiKey = "api-key";
    private const string AuthFieldApiKey = "apiKey";

    public IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods()
    {
        return [
            new(AuthMethodApiKey, "API key", [
                new(AuthFieldApiKey, AuthenticationFieldKind.Password, "API key", true, "You can find your API key in Lidarr's Settings > General page"),
            ])
        ];
    }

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

        await GetClient(url, apiKey).Api.V1.System.Status.GetAsync(cancellationToken: cancellationToken);

        return apiKey;
    }

    public async Task<IFinder> ConnectAsync(string url, string authToken, CancellationToken cancellationToken = default)
    {
        url = url.TrimEnd('/');

        Logger.LogDebug("Connecting to Lidarr server at {URL}", url);

        var client = GetClient(url, authToken);
        await client.Api.V1.System.Status.GetAsync(cancellationToken: cancellationToken);

        return new LidarrFinder(Library, url, authToken, client, LoggerFactory.CreateLogger<LidarrFinder>());
    }

    private static LidarrClient GetClient(string baseUrl, string? apiKey)
    {
        IAuthenticationProvider auth = apiKey == null
            ? new AnonymousAuthenticationProvider()
            : new ApiKeyAuthenticationProvider(apiKey, "X-Api-Key", ApiKeyAuthenticationProvider.KeyLocation.Header);

        var adapter = new HttpClientRequestAdapter(auth)
        {
            BaseUrl = baseUrl
        };

        return new LidarrClient(adapter);
    }
}
