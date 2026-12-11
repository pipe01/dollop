namespace Dollop.API;

public interface IHavePersistentState
{
    Task<string> SaveAsync();
    Task RestoreAsync(string state);
}
