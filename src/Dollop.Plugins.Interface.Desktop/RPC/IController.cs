namespace Dollop.Plugins.Interface.Desktop.RPC;

public interface IController
{
    string Name => GetType().Name;
}
