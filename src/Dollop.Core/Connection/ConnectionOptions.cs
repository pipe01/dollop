namespace Dollop.Core.Connection;

public record ConnectionOptions(string? ID, string? BaseURL, string? AccessToken)
{
    public ConnectionOptions() : this(null, null, null) { }
}
