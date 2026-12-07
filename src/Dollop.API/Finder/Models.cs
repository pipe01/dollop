namespace Dollop.API.Finder;

public enum FoundItemKind
{
    Album,
    Artist,
}

public record FoundItem(FoundItemKind Kind, string MusicBrainzId, string Name, string[]? Artists, ImageSet Images, string? LibraryId, double? Completion);

public enum DownloadStatus
{
    Ok,
    Warning,
    Error,
}

public record DownloadingItem(string Id, string Name, string Artist, string[]? StatusMessages, ImageSet Images, float Progress, string Stage, DownloadStatus Status);

public record FinderLinks(string? Queue);
