using Jellyfin.Sdk;
using Jellyfin.Sdk.Generated.Models;

namespace Dollop.Core.Library;

public interface ILibrary
{
    Task Refresh();
    Task<Album> LookupAlbum(Guid id);
}

internal class Library(JellyfinApiClient Jellyfin) : ILibrary
{
    private readonly Dictionary<Guid, Album> Albums = [];

    public async Task Refresh()
    {
        Albums.Clear();

        int cursor = 0;
        while (true)
        {
            var results = await Jellyfin.Items.GetAsync(r =>
            {
                r.QueryParameters.IncludeItemTypes = [BaseItemKind.MusicAlbum];
                r.QueryParameters.Fields = [ItemFields.ChildCount, ItemFields.ProviderIds];
                r.QueryParameters.StartIndex = cursor;
            });

            if ((results?.Items?.Count ?? 0) == 0)
                break;
            cursor += results!.Items!.Count;

            foreach (var item in results!.Items!)
            {
                if (!item.ProviderIds!.AdditionalData.TryGetValue("MusicBrainzReleaseGroup", out var mbID))
                    continue;

                Albums.Add(item.Id!.Value, new(
                    JellyfinID: item.Id.Value,
                    MBReleaseGroupID: (Guid)mbID,
                    Title: item.Name!,
                    Artists: [.. item.Artists!],
                    Year: item.ProductionYear ?? 0,
                    TotalSeconds: ((float)item.RunTimeTicks!) / 10_000_000,
                    SongCount: item.ChildCount!.Value
                ));
            }
        }
    }

    public async Task<Album> LookupAlbum(Guid id)
    {
        var item = await Jellyfin.Items[id].GetAsync();

        throw new NotImplementedException();
    }
}
