using Dollop.API;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Library.Fake;

class FakeConnection(ILogger<FakeConnection> Logger, ILoggerFactory LoggerFactory) : IConnection<ILibraryProvider>
{
    public string ID => "fake";
    public string Name => "Fake library (testing)";
    public string Icon => "data:image/svg+xml;base64," + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32"><rect width="32" height="32" rx="6" fill="#888"/><text x="16" y="23" font-size="20" font-family="sans-serif" text-anchor="middle" fill="#fff">?</text></svg>"""));

    public IReadOnlyCollection<ConnectionAuthenticationMethod> GetConnectionAuthenticationMethods() =>
        [new("none", "No authentication", [])];

    public Task<bool> CheckURLAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            FakeLibraryOptions.Parse(url);
            return Task.FromResult(true);
        }
        catch (Exception e)
        {
            Logger.LogDebug(e, "Invalid fake library URL {URL}", url);
            return Task.FromResult(false);
        }
    }

    public Task<string> GetAuthTokenAsync(string url, string authMethodId, IReadOnlyDictionary<string, string?> fieldValues, CancellationToken cancellationToken = default)
    {
        if (authMethodId != "none")
            throw new InvalidAuthMethodException(authMethodId);

        return Task.FromResult("fake-token");
    }

    public Task<ILibraryProvider> ConnectAsync(string url, string authToken, CancellationToken cancellationToken = default)
    {
        var options = FakeLibraryOptions.Parse(url);
        var logger = LoggerFactory.CreateLogger<FakeLibraryProvider>();
        return Task.FromResult<ILibraryProvider>(new FakeLibraryProvider(options, logger));
    }
}
