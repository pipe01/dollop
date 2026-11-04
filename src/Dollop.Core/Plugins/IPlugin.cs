using Microsoft.Extensions.DependencyInjection;

namespace Dollop.Core.Plugins;

public interface IPlugin
{
    string ID { get; }

    void OnBuild(IServiceCollection services) { }

    Task StartAsync() => Task.CompletedTask;
    Task StopAsync() => Task.CompletedTask;
}
