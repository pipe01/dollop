namespace Dollop.Core.RPC;

public interface IController
{
    string Name => GetType().Name;
}
