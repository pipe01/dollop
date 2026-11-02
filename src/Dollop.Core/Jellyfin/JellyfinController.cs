using Dollop.Core.Desktop.RPC;
using Jellyfin.Sdk;

namespace Dollop.Core.Jellyfin;

public class JellyfinController(JellyfinSdkSettings SdkSettings, JellyfinApiClient ApiClient, ISettingsSection<JellyfinOptions> Options) : IController
{
    public async Task<string?> CheckSavedAuth()
    {
        if (Options.Current.BaseURL != null && Options.Current.AccessToken != null)
        {
            SdkSettings.SetServerUrl(Options.Current.BaseURL);
            SdkSettings.SetAccessToken(Options.Current.AccessToken);

            await ApiClient.Users.Me.GetAsync();
            return Options.Current.BaseURL;
        }

        return null;
    }

    public async Task<bool> LogIn(string baseUrl, string username, string password)
    {
        SdkSettings.SetServerUrl(baseUrl);

        var result = await ApiClient.Users.AuthenticateByName.PostAsync(new()
        {
            Username = username,
            Pw = password,
        });

        if (result != null)
        {
            SdkSettings.SetAccessToken(result.AccessToken);
            Options.Update(o => o with { BaseURL = baseUrl, AccessToken = result.AccessToken });

            return true;
        }

        return false;
    }
}
