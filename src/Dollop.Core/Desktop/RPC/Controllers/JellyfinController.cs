using Jellyfin.Sdk;

namespace Dollop.Core.Desktop.RPC.Controllers;

public class JellyfinController(JellyfinSdkSettings SdkSettings, JellyfinApiClient ApiClient) : IController
{
    public async Task LogIn(string username, string password)
    {
        var result = await ApiClient.Users.AuthenticateByName.PostAsync(new()
        {
            Username = username,
            Pw = password,
        });

        SdkSettings.SetAccessToken(result?.AccessToken);
    }
}
