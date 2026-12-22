using System.Runtime.CompilerServices;

namespace Dollop.API;

/// <summary>
/// Represents a generic window that the user may interact with.
/// </summary>
public interface IWindowService
{
    /// <summary>
    /// Occurs when the window is closing. If any event handler sets the <see cref="StrongBox{T}.Value"/> to <c>true</c>,
    /// the window will close but program will not be stopped. Otherwise, the program will stop.
    /// </summary>
    event Action<StrongBox<bool>> Closing;

    /// <summary>
    /// Activates the window, e.g. by raising it to the front or focusing it.
    /// If the window is not currently open, it should be opened.
    /// </summary>
    void Activate();
}
