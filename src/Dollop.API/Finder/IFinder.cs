namespace Dollop.API.Finder;

public enum FoundItemKind
{
    Album,
    Artist,
}

public record FoundItem(FoundItemKind Kind, string MusicBrainzId, string Name, string[]? Artists, ImageSet Images, string? LibraryId);

public interface IFinder
{
    Task<IReadOnlyList<FoundItem>> Search(string query, FoundItemKind? kind = null, CancellationToken cancellationToken = default);
}
