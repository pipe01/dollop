namespace Dollop.API;

/// <summary>
/// Represents a generic window that the user may interact with.
/// </summary>
public interface IWindowService
{
    /// <summary>
    /// Activates the window, e.g. by raising it to the front or focusing it.
    /// If the window is not currently open, it should be opened.
    /// </summary>
    void Activate();
}
