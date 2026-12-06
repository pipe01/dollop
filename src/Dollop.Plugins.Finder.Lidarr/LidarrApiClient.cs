using System.Net;
using System.Text.Json;
using Dollop.API;

namespace Dollop.Plugins.Finder.Lidarr;

public record LidarrSystemStatus(string? AppName, string? Version);

/// <summary>
/// Thin wrapper around a user's own Lidarr instance's API (<c>/api/v1</c>), authenticated with an API key.
/// </summary>
public class LidarrApiClient(HttpClient http, string baseUrl, string apiKey)
{
    static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string BaseUrl { get; } = baseUrl.TrimEnd('/');

    /// <summary>
    /// Gets the instance's status. Also serves as a check that the API key is valid.
    /// </summary>
    /// <exception cref="InvalidCredentialsException">The API key was rejected.</exception>
    /// <exception cref="UnsuccessfulHTTPResponseException">The server returned any other unsuccessful response.</exception>
    public Task<LidarrSystemStatus> GetSystemStatus(CancellationToken cancellationToken = default)
        => Get<LidarrSystemStatus>("/api/v1/system/status", cancellationToken);

    async Task<T> Get<T>(string path, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, BaseUrl + path);
        request.Headers.Add("X-Api-Key", apiKey);

        using var response = await http.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new InvalidCredentialsException();
        if (!response.IsSuccessStatusCode)
            throw new UnsuccessfulHTTPResponseException((int)response.StatusCode);

        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken)
            ?? throw new InvalidDataException($"Empty response from {path}");
    }
}
