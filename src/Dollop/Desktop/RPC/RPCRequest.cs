using System.Text.Json;

namespace Dollop.Desktop.RPC;

public struct RPCRequest
{
    public required int RequestID { get; set; }
    public required string Controller { get; set; }
    public required string Method { get; set; }
    public required JsonElement[] Arguments { get; set; }
}
