namespace Dollop.Core.Jellyfin;

public record JellyfinOptions(string? BaseURL, string? AccessToken)
{
    public JellyfinOptions() : this(null, null) { }
}
