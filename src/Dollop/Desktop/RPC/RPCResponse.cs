namespace Dollop.Desktop.RPC;

public record struct RPCResponse(int RequestID, bool IsError, object? Data);
