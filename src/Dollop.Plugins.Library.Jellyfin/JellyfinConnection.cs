using Dollop.API;
using Jellyfin.Sdk;
using Jellyfin.Sdk.Generated.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;

namespace Dollop.Plugins.Library.Jellyfin;

class JellyfinConnection(ILogger<JellyfinConnection> Logger, ILoggerFactory LoggerFactory) : IConnection<ILibraryProvider>
{
    public string ID => "jellyfin";
    public string Name => "Jellyfin";
    public string Icon => "data:image/svg+xml;base64,PHN2ZyB3aWR0aD0iNzIiIGhlaWdodD0iNzIiIHZpZXdCb3g9IjAgMCA3MiA3MiIgZmlsbD0ibm9uZSIgeG1sbnM9Imh0dHA6Ly93d3cudzMub3JnLzIwMDAvc3ZnIj4KPGcgY2xpcC1wYXRoPSJ1cmwoI2NsaXAwXzIxMzhfMzcwNSkiPgo8cGF0aCBkPSJNMjQuMjExNiA0OS4xNTgxQzIyLjY1OTkgNDYuMDQyNCAzMi44Mzc4IDI3LjU4NzkgMzUuOTk5OSAyNy41ODc5QzM5LjE2NjYgMjcuNTg5NSA0OS4zMjI4IDQ2LjA3NjQgNDcuNzg4MiA0OS4xNTgxQzQ2LjI1MzYgNTIuMjM5OCAyNS43NjMyIDUyLjI3MzggMjQuMjExNiA0OS4xNTgxWiIgZmlsbD0idXJsKCNwYWludDBfbGluZWFyXzIxMzhfMzcwNSkiLz4KPHBhdGggZmlsbC1ydWxlPSJldmVub2RkIiBjbGlwLXJ1bGU9ImV2ZW5vZGQiIGQ9Ik0wLjQ4MTg2MSA2NC45OTUxQy00LjE5NDc5IDU1LjYwNDcgMjYuNDc2NSAwIDM2IDBDNDUuNTMyOCAwIDc2LjE1MyA1NS43MTMgNzEuNTI3NCA2NC45OTUxQzY2LjkwMTggNzQuMjc3MyA1LjE1ODUyIDc0LjM4NTYgMC40ODE4NjEgNjQuOTk1MVpNMTIuNzM1OCA1Ni44NDdDMTUuODAwNSA2Mi45OTk1IDU2LjI1MzYgNjIuOTMxNCA1OS4yODQzIDU2Ljg0N0M2Mi4zMTQ5IDUwLjc2MSA0Mi4yNTE1IDE0LjI2MDUgMzYuMDA5MyAxNC4yNjA1QzI5Ljc2NyAxNC4yNjA1IDkuNjcxMTggNTAuNjk0NCAxMi43MzU4IDU2Ljg0N1oiIGZpbGw9InVybCgjcGFpbnQxX2xpbmVhcl8yMTM4XzM3MDUpIi8+CjwvZz4KPGRlZnM+CjxsaW5lYXJHcmFkaWVudCBpZD0icGFpbnQwX2xpbmVhcl8yMTM4XzM3MDUiIHgxPSIxMS45OTk5IiB5MT0iMzAuMDAwNiIgeDI9IjcxLjk5ODkiIHkyPSI2My4wMDI0IiBncmFkaWVudFVuaXRzPSJ1c2VyU3BhY2VPblVzZSI+CjxzdG9wIHN0b3AtY29sb3I9IiNBQTVDQzMiLz4KPHN0b3Agb2Zmc2V0PSIxIiBzdG9wLWNvbG9yPSIjMDBBNERDIi8+CjwvbGluZWFyR3JhZGllbnQ+CjxsaW5lYXJHcmFkaWVudCBpZD0icGFpbnQxX2xpbmVhcl8yMTM4XzM3MDUiIHgxPSIxMiIgeTE9IjI5Ljk5OTIiIHgyPSI3MS45OTkiIHkyPSI2My4wMDEiIGdyYWRpZW50VW5pdHM9InVzZXJTcGFjZU9uVXNlIj4KPHN0b3Agc3RvcC1jb2xvcj0iI0FBNUNDMyIvPgo8c3RvcCBvZmZzZXQ9IjEiIHN0b3AtY29sb3I9IiMwMEE0REMiLz4KPC9saW5lYXJHcmFkaWVudD4KPGNsaXBQYXRoIGlkPSJjbGlwMF8yMTM4XzM3MDUiPgo8cmVjdCB3aWR0aD0iNzIiIGhlaWdodD0iNzIiIGZpbGw9IndoaXRlIi8+CjwvY2xpcFBhdGg+CjwvZGVmcz4KPC9zdmc+";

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

        var (client, _) = GetClient(url, null);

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

    public async Task<ILibraryProvider> ConnectAsync(string url, string authToken, CancellationToken cancellationToken = default)
    {
        Logger.LogDebug("Getting library for server at {URL}", url);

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

        return new JellyfinLibraryProvider(client, url, requestAdapter, LoggerFactory.CreateLogger<JellyfinLibraryProvider>());
    }
}
