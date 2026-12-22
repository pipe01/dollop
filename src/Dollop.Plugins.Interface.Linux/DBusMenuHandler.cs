using Tmds.DBus.Protocol;
using Generated.DBus;
using Dollop.API;
using Microsoft.Extensions.Hosting;

namespace Dollop.Plugins.Interface.Linux;

class DBusMenuHandler : DBusHandler, IDisposable, IdbusmenuHandler, IdbusmenuProperties
{
    public const string MenuPath = "/MenuBar";

    private const int RootId = 0;
    private const int ShowId = 1;
    private const int PlayPauseId = 2;
    private const int PreviousId = 3;
    private const int NextId = 4;
    private const int Separator1Id = 5;
    private const int QuitId = 6;
    private const int Separator2Id = 7;

    private readonly IPlayer Player;
    private readonly IWindowService? Window;
    private readonly IHostApplicationLifetime AppLifetime;

    private volatile PlayerState State = PlayerState.Empty;
    private const uint Revision = 1;

    uint IdbusmenuProperties.Version => 3;
    string IdbusmenuProperties.Status => "normal";

    private IDisposable Subscription;

    public DBusMenuHandler(DBusConnection connection, IPlayer player, IWindowService? window, IHostApplicationLifetime appLifetime)
        : base(connection, MenuPath, false)
    {
        Player = player;
        Window = window;
        AppLifetime = appLifetime;

        Subscription = player.State.Subscribe(OnStateUpdated);
    }

    public void Dispose()
    {
        Subscription.Dispose();
    }

    private readonly int[] ChildIds = [ShowId, Separator1Id, PlayPauseId, PreviousId, NextId, Separator2Id, QuitId];

    private Dictionary<string, VariantValue> GetItemProperties(int id)
    {
        var hasSong = State.Song != null;

        return id switch
        {
            RootId => new() { ["children-display"] = VariantValue.String("submenu") },
            ShowId => new()
            {
                ["label"] = VariantValue.String("Show Dollop"),
                ["enabled"] = VariantValue.Bool(Window != null),
            },
            PlayPauseId => new()
            {
                ["label"] = VariantValue.String(State.IsPaused ? "Play" : "Pause"),
                ["icon-name"] = VariantValue.String(State.IsPaused ? "media-playback-start" : "media-playback-pause"),
                ["enabled"] = VariantValue.Bool(hasSong),
            },
            PreviousId => new()
            {
                ["label"] = VariantValue.String("Previous"),
                ["icon-name"] = VariantValue.String("media-skip-backward"),
                ["enabled"] = VariantValue.Bool(hasSong),
            },
            NextId => new()
            {
                ["label"] = VariantValue.String("Next"),
                ["icon-name"] = VariantValue.String("media-skip-forward"),
                ["enabled"] = VariantValue.Bool(hasSong),
            },
            Separator1Id or Separator2Id => new() { ["type"] = VariantValue.String("separator") },
            QuitId => new()
            {
                ["label"] = VariantValue.String("Quit"),
                ["icon-name"] = VariantValue.String("application-exit"),
            },
            _ => [],
        };
    }

    private Dictionary<string, VariantValue> GetFilteredProperties(int id, string[] propertyNames)
    {
        var props = GetItemProperties(id);

        if (propertyNames.Length == 0)
            return props;

        return props.Where(p => propertyNames.Contains(p.Key)).ToDictionary();
    }

    private VariantValue GetLayoutItem(int id, string[] propertyNames)
    {
        // There are no submenus, so all child items have an empty children array
        return VariantValue.Struct(
            VariantValue.Int32(id),
            new Dict<string, VariantValue>(GetFilteredProperties(id, propertyNames)).AsVariantValue(),
            VariantValue.ArrayOfVariant(Array.Empty<VariantValue>()));
    }

    private void OnStateUpdated(PlayerState state)
    {
        var previous = State;
        State = state;

        if (previous.IsPaused == state.IsPaused && (previous.Song is null) == (state.Song is null))
            return;

        Connection.EmitItemsPropertiesUpdated(Path,
            [.. new[] { PlayPauseId, PreviousId, NextId }.Select(id => (id, GetItemProperties(id)))],
            []);
    }

    ValueTask<(uint Revision, (int, Dictionary<string, VariantValue>, VariantValue[]) Layout)> IdbusmenuHandler.GetLayoutAsync(int parentId, int recursionDepth, string[] propertyNames)
    {
        VariantValue[] children = parentId == RootId && recursionDepth != 0
            ? [.. ChildIds.Select(id => GetLayoutItem(id, propertyNames))]
            : [];

        return ValueTask.FromResult((Revision, (parentId, GetFilteredProperties(parentId, propertyNames), children)));
    }

    ValueTask<(int, Dictionary<string, VariantValue>)[]> IdbusmenuHandler.GetGroupPropertiesAsync(int[] ids, string[] propertyNames)
    {
        if (ids.Length == 0)
            ids = [RootId, .. ChildIds];

        return ValueTask.FromResult<(int, Dictionary<string, VariantValue>)[]>(
            [.. ids.Select(id => (id, GetFilteredProperties(id, propertyNames)))]
        );
    }

    ValueTask<VariantValue> IdbusmenuHandler.GetPropertyAsync(int id, string name)
    {
        if (GetItemProperties(id).TryGetValue(name, out var value))
            return ValueTask.FromResult(value);

        throw new DBusErrorReplyException("org.freedesktop.DBus.Error.InvalidArgs", $"Unknown property {name} on item {id}");
    }

    async ValueTask IdbusmenuHandler.EventAsync(int id, string eventId, VariantValue data, uint timestamp)
    {
        if (eventId != "clicked")
            return;

        switch (id)
        {
            case ShowId:
                Window?.Activate();
                break;

            case PlayPauseId:
                Player.SetPaused(!State.IsPaused);
                break;

            case PreviousId:
                await Player.SkipBackwards();
                break;

            case NextId:
                await Player.SkipForwards();
                break;

            case QuitId:
                AppLifetime.StopApplication();
                break;
        }
    }

    ValueTask<bool> IdbusmenuHandler.AboutToShowAsync(int id) => ValueTask.FromResult(false);

    ValueTask IdbusmenuHandler.HandleGetPropertyAsync(IdbusmenuHandler.GetPropertyContext context)
        => context.Handle(this);

    ValueTask IdbusmenuHandler.HandleGetAllPropertiesAsync(IdbusmenuHandler.GetAllPropertiesContext context)
        => context.Handle(this);
}
