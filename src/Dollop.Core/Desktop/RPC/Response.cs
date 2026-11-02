namespace Dollop.Core.Desktop.RPC;

public struct Response
{
    public required int RequestID { get; set; }
    public required bool IsError { get; set; }
    public required object? Data { get; set; }
}
