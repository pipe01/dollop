namespace Dollop.API.Finder;

public enum FoundItemKind
{
    Album,
    Artist,
}

public record FoundItem(FoundItemKind Kind, string MusicBrainzId, string Name, string[]? Artists, ImageSet Images, string? LibraryId);

public interface IFinder
{
    Task<bool> NeedsAuth(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FoundItem>> Search(string query, FoundItemKind? kind = null, CancellationToken cancellationToken = default);

    Task<PageWithTotal<FoundItem>> GetSidebarItems(int offset, int limit, CancellationToken cancellationToken = default);
}
