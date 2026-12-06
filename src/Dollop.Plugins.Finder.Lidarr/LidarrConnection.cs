using Dollop.API;
using Dollop.API.Finder;
using Lidarr.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace Dollop.Plugins.Finder.Lidarr;

class LidarrConnection(ILogger<LidarrConnection> Logger, ILibrary Library, IResourceManager ResourceManager) : IConnection<IFinder>
{
    private static readonly HttpClient Http = new();

    public string ID => "lidarr";
    public string Name => "Lidarr";
    public Guid Icon { get; } = ResourceManager.Register("image/svg+xml", "lidarr.svg");

    private const string AuthMethodApiKey = "api-key";
    private const string AuthFieldApiKey = "apiKey";
    private const string AuthMethodWithPassword = "with-password";
    private const string AuthFieldUsername = "username";
    private const string AuthFieldPassword = "password";

    public IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods()
    {
        return [
            new(AuthMethodWithPassword, "Username and password", [
                new(AuthFieldUsername, AuthenticationFieldKind.Text, "Username", true),
                new(AuthFieldPassword, AuthenticationFieldKind.Password, "Password", false),
            ]),
            new(AuthMethodApiKey, "API key", [new(AuthFieldApiKey, AuthenticationFieldKind.Password, "API key", true)])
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
        string apiKey;

        if (authMethodId == AuthMethodApiKey)
        {
            if (!fieldValues.TryGetValue(AuthFieldUsername, out var username))
                throw new MissingAuthFieldException(AuthFieldUsername);
            if (!fieldValues.TryGetValue(AuthFieldPassword, out var password))
                throw new MissingAuthFieldException(AuthFieldPassword);

            var body = new MultipartBody();
            body.AddOrReplacePart("username", "text/plain", username);
            body.AddOrReplacePart("password", "text/plain", password);
            body.AddOrReplacePart("rememberMe", "text/plain", "off");

            await GetClient(url, null).Login.PostAsync(body, cancellationToken: cancellationToken);
            apiKey = "";
        }
        else if (authMethodId == AuthMethodWithPassword)
        {

            if (!fieldValues.TryGetValue(AuthFieldApiKey, out apiKey) || string.IsNullOrWhiteSpace(apiKey))
                throw new MissingAuthFieldException(AuthFieldApiKey);
        }
        else
        {
            throw new InvalidAuthMethodException(authMethodId);
        }

        await GetClient(url, apiKey).Api.V1.System.Status.GetAsync(cancellationToken: cancellationToken);

        return apiKey;
    }

    public async Task<IFinder> ConnectAsync(string url, string authToken, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Connecting to Lidarr server at {URL}", url);

        var client = GetClient(url, authToken);
        await client.Api.V1.System.Status.GetAsync(cancellationToken: cancellationToken);

        return new LidarrFinder(Library, client);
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
