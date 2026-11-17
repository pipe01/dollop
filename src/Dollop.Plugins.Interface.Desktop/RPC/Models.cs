using System.Reactive;
using System.Text.Json;

namespace Dollop.Plugins.Interface.Desktop.RPC;

public record struct RPCRequest(int RequestID, string Controller, string Method, JsonElement[] Arguments);
public record struct RPCResponse(int RequestID, bool IsError, object? Data);
public record struct ServerEvent(string Controller, string Event, object? Data);
public record struct ObservableNotification(int SubscriptionID, NotificationKind Kind, object? Data);
