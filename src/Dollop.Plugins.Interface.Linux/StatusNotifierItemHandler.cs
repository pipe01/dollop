using Tmds.DBus.Protocol;
using Generated.DBus;
using System.Reflection;
using Dollop.API;

namespace Dollop.Plugins.Interface.Linux;

class StatusNotifierItemHandler : DBusHandler, IStatusNotifierItemHandler, IStatusNotifierItemProperties
{
    public string Name
    {
        get
        {
            return $"org.freedesktop.StatusNotifierItem-{Environment.ProcessId}-0";
        }
    }

    string IStatusNotifierItemProperties.Category => "ApplicationStatus";

    string IStatusNotifierItemProperties.Id =>
#if DEBUG
        "dollop-debug"
#else
        "dollop"
#endif
        ;

    string IStatusNotifierItemProperties.Title =>
#if DEBUG
        "Dollop (debug)"
#else
        "Dollop"
#endif
        ;

    string IStatusNotifierItemProperties.Status => "Active";

    int IStatusNotifierItemProperties.WindowId => 0;

    ObjectPath IStatusNotifierItemProperties.Menu => new(DBusMenuHandler.MenuPath);

    bool IStatusNotifierItemProperties.ItemIsMenu => false;

    public (int, int, byte[])[] IconPixmap { get; }

    (string, (int, int, byte[])[], string, string) IStatusNotifierItemProperties.ToolTip => ("", [], "", "");

    private readonly IWindowService? Window;

    public StatusNotifierItemHandler(DBusConnection connection, IWindowService? window) : base(connection, "/StatusNotifierItem", false)
    {
        Window = window;

        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("tray-icon")!;
        var data = new byte[stream.Length];
        stream.ReadExactly(data);

        IconPixmap = [(16, 16, data)];
    }

    ValueTask IStatusNotifierItemHandler.ActivateAsync(int x, int y)
    {
        Window?.Activate();

        return ValueTask.CompletedTask;
    }

    ValueTask IStatusNotifierItemHandler.ContextMenuAsync(int x, int y) => ValueTask.CompletedTask;

    ValueTask IStatusNotifierItemHandler.HandleGetAllPropertiesAsync(IStatusNotifierItemHandler.GetAllPropertiesContext context)
        => context.Handle(this);

    ValueTask IStatusNotifierItemHandler.HandleGetPropertyAsync(IStatusNotifierItemHandler.GetPropertyContext context)
        => context.Handle(this);

    ValueTask IStatusNotifierItemHandler.ProvideXdgActivationTokenAsync(string token) => ValueTask.CompletedTask;

    ValueTask IStatusNotifierItemHandler.ScrollAsync(int delta, string orientation) => ValueTask.CompletedTask;

    ValueTask IStatusNotifierItemHandler.SecondaryActivateAsync(int x, int y) => ValueTask.CompletedTask;
}
