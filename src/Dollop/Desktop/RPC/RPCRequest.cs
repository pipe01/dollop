using System.Text.Json;

namespace Dollop.Desktop.RPC;

public record struct RPCRequest(int RequestID, string Controller, string Method, JsonElement[] Arguments);

