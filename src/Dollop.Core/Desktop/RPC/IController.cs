namespace Dollop.Core.Desktop.RPC;

public interface IController
{
    string Name => GetType().Name;
}
