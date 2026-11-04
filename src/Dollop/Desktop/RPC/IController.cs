namespace Dollop.Desktop.RPC;

public interface IController
{
    string Name => GetType().Name;
}
