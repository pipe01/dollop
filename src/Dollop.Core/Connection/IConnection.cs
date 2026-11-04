using Dollop.Core.Library;

namespace Dollop.Core.Connection;

public interface IConnection
{
    string ID { get; }
    string Name { get; }

    Task<bool> CheckURLAsync(string url);

    Task<string> GetAuthTokenAsync(string url, string username, string password);
    Task<ILibraryProvider> GetProviderAsync(string url, string authToken);
}
