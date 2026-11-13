using Dollop.API;
using Jellyfin.Sdk;
using Jellyfin.Sdk.Generated.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;

namespace Dollop.Plugins.Library.Jellyfin;

public class JellyfinConnection(ILogger<JellyfinConnection> Logger, ILoggerProvider LoggerProvider) : IConnection
{
    public string ID => "jellyfin";
    public string Name => "Jellyfin";

    private static (JellyfinApiClient, IRequestAdapter) GetClient(string url, string? accessToken)
    {
        var sdkSettings = new JellyfinSdkSettings();
        var authProvider = new JellyfinAuthenticationProvider(sdkSettings);
        var requestAdapter = new JellyfinRequestAdapter(authProvider, sdkSettings);
        var apiClient = new JellyfinApiClient(requestAdapter);

        sdkSettings.Initialize("Dollop", "0.1.0", Environment.MachineName, Environment.MachineName);
        sdkSettings.SetServerUrl(url);
        sdkSettings.SetAccessToken(accessToken);

        return (apiClient, requestAdapter);
    }

    public async Task<bool> CheckURLAsync(string url, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Checking Jellyfin server at {}", url);

        var (client, _) = GetClient(url, null);

        try
        {
            await client.System.Ping.GetAsync(cancellationToken: cancellationToken);
            return true;
        }
        catch (Exception e)
        {
            Logger.LogDebug(e, "Failed to check URL {}", url);
            return false;
        }
    }

    public async Task<string> GetAuthTokenAsync(string url, string username, string password, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Logging into Jellyfin server at {}", url);

        var (client, _) = GetClient(url, null);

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

    public async Task<ILibraryProvider> GetProviderAsync(string url, string authToken, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting library for server at {}", url);

        var (client, requestAdapter) = GetClient(url, authToken);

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

        return new JellyfinLibraryProvider(client, requestAdapter, LoggerProvider.CreateLogger(nameof(JellyfinLibraryProvider)));
    }
}
