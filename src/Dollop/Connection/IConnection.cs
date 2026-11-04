using Dollop.Library;

namespace Dollop.Connection;

public interface IConnection
{
    string ID { get; }
    string Name { get; }

    Task<bool> CheckURLAsync(string url, CancellationToken cancellationToken = default);

    Task<string> GetAuthTokenAsync(string url, string username, string password, CancellationToken cancellationToken = default);
    Task<ILibraryProvider> GetProviderAsync(string url, string authToken, CancellationToken cancellationToken = default);
}
