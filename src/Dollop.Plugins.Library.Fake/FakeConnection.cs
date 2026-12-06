using Dollop.API;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Library.Fake;

class FakeConnection(ILogger<FakeConnection> Logger, ILoggerFactory LoggerFactory, IResourceManager ResourceManager) : IConnection<ILibraryProvider>
{
    public string ID => "fake";
    public string Name => "Fake library (testing)";
    public Guid Icon { get; } = ResourceManager.Register("image/svg+xml", "fake.svg");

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
