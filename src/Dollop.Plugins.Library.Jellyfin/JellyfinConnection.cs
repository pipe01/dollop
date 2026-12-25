using Dollop.API;
using Jellyfin.Sdk;
using Jellyfin.Sdk.Generated.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;

namespace Dollop.Plugins.Library.Jellyfin;

class JellyfinConnection(ILogger<JellyfinConnection> Logger, ILoggerFactory LoggerFactory, IResourceManager ResourceManager) : IConnection<ILibraryProvider>
{
    public string ID => "jellyfin";
    public string Name => "Jellyfin";
    public Guid Icon { get; } = ResourceManager.Register("image/svg+xml", "jellyfin.svg");

    private static (JellyfinApiClient, JellyfinSdkSettings, IRequestAdapter) GetClient(string url, string? accessToken)
    {
        var sdkSettings = new JellyfinSdkSettings();
        var authProvider = new JellyfinAuthenticationProvider(sdkSettings);
        var requestAdapter = new JellyfinRequestAdapter(authProvider, sdkSettings);
        var apiClient = new JellyfinApiClient(requestAdapter);

        sdkSettings.Initialize("Dollop", "0.2.0", Environment.MachineName, Environment.MachineName);
        sdkSettings.SetServerUrl(url);
        sdkSettings.SetAccessToken(accessToken);

        return (apiClient, sdkSettings, requestAdapter);
    }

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
        ];
    }

    public async Task<bool> CheckURLAsync(string url, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Checking Jellyfin server at {URL}", url);

        var (client, _, _) = GetClient(url, null);

        try
        {
            await client.System.Ping.GetAsync(cancellationToken: cancellationToken);
            return true;
        }
        catch (Exception e)
        {
            Logger.LogDebug(e, "Failed to check URL {URL}", url);
            return false;
        }
    }

    public async Task<string> GetAuthTokenAsync(string url, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues, CancellationToken cancellationToken = default)
    {
        if (authMethodId != AuthMethodWithPassword)
            throw new InvalidAuthMethodException(authMethodId);

        if (!fieldValues.TryGetValue(AuthFieldUsername, out var username))
            throw new MissingAuthFieldException(AuthFieldUsername);
        if (!fieldValues.TryGetValue(AuthFieldPassword, out var password))
            throw new MissingAuthFieldException(AuthFieldPassword);

        Logger.LogDebug("Logging into Jellyfin server at {URL}", url);

        var (client, _, _) = GetClient(url, null);

        AuthenticationResult? result;

        try
        {
            result = await client.Users.AuthenticateByName.PostAsync(new()
            {
                Username = username,
                Pw = password,
            }, cancellationToken: cancellationToken);
        }
        catch (ApiException e)
        {
            if (e.ResponseStatusCode == 401)
                throw new InvalidCredentialsException();
            else
                throw new UnsuccessfulHTTPResponseException(e.ResponseStatusCode);
        }

        if (result?.AccessToken == null)
            throw new InvalidOperationException("Response did not contain an access token");

        return result.AccessToken;
    }

    public async Task<ILibraryProvider> ConnectAsync(string url, string authToken, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting library for server at {URL}", url);

        var (client, sdkSettings, requestAdapter) = GetClient(url, authToken);

        try
        {
            await client.Users.Me.GetAsync(cancellationToken: cancellationToken);
        }
        catch (ApiException e)
        {
            if (e.ResponseStatusCode == 401)
                throw new InvalidCredentialsException();
            else
                throw new UnsuccessfulHTTPResponseException(e.ResponseStatusCode);
        }

        return new JellyfinLibraryProvider(client, sdkSettings, url, requestAdapter, LoggerFactory.CreateLogger<JellyfinLibraryProvider>());
    }
}
