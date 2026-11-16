namespace Dollop.Plugins.Interface.Desktop.RPC;

enum ClientMessageKind
{
    Request = 0,
    Cancel = 1,
}

enum ServerMessageKind
{
    Response = 9,
    Event = 8,
}
