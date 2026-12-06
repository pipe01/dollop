using Dollop.API;
using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Plugins.Library.Fake;

/// <summary>
/// A library made of generated data, for testing the app against huge libraries without a real server.
/// Pick "Fake library" on the setup screen and use a URL like <c>fake://local?songs=200000&amp;latency=50</c>.
/// </summary>
public class Plugin : IPlugin
{
    public string ID => "Dollop.Plugins.Library.Fake";

    void IPlugin.OnRegister(IServiceCollection services)
    {
        services.AddSingleton<IConnection<ILibraryProvider>, FakeConnection>();
    }
}
