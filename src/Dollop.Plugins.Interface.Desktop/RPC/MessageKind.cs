namespace Dollop.Plugins.Interface.Desktop.RPC;

enum ClientMessageKind
{
    Request = 0,
    Cancel = 1,
    Subscribe = 2,
    Unsubscribe = 3,
}

enum ServerMessageKind
{
    Response = 9,
    Event = 8,
    ObservableNotification = 7,
}
