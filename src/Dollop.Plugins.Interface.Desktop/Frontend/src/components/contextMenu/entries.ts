import { AlbumCovers, Copy, Disc, Link, ListPlus, MinusCircle, Play, Share, Trash, User } from "@boxicons/vue";

import { router } from "@/router";
import { getSong, isAlbum, isArtist, isPlaylist, isSong, linkToItem, type LibraryItem } from "@/utils";
import { SearchResultKind, type PlaylistItem, type ShortArtist } from "@/rpc.generated";
import AddToPlaylistSub from "./AddToPlaylistSub.vue";
import { deletePlaylist, enqueueSongs, playContainer, removeSongsFromPlaylist } from "./operations";
import type { MaybeMenuEntry, MenuEntry, MenuTarget } from "./types";
import { h } from "vue";

type Provider = (target: MenuTarget) => MaybeMenuEntry[] | undefined;

const separator: MenuEntry = { type: "separator" };

function goToArtist(artists: ShortArtist[]): MenuEntry | undefined {
  const link = (a: ShortArtist) => () => router.push({ name: "artist", params: { id: a.id } });

  if (artists.length == 0) return undefined;
  if (artists.length == 1) return { type: "item", label: "Go to artist", icon: User, run: link(artists[0]!) };

  return {
    type: "sub",
    label: "Go to artist",
    icon: User,
    children: artists.map((a) => ({ type: "item", label: a.name, run: link(a) })),
  };
}

function shareSubmenu(items: { shareUrl: string | undefined; mbID: string | undefined }[]): MaybeMenuEntry {
  return (
    items.some((i) => i.shareUrl || i.mbID) && {
      type: "sub",
      label: "Share",
      icon: Share,
      children: [
        items.some((i) => i.shareUrl) && {
          type: "item",
          label: "Copy URL" + (items.length == 1 ? "" : "s"),
          icon: Link,
          run: () =>
            navigator.clipboard.writeText(
              items
                .filter((i) => i.shareUrl)
                .map((i) => i.shareUrl)
                .join("\n"),
            ),
        },
        items.some((i) => i.mbID) && {
          type: "item",
          label: "Copy MusicBrainz ID" + (items.length == 1 ? "" : "s"),
          icon: Copy,
          run: () =>
            navigator.clipboard.writeText(
              items
                .filter((i) => i.mbID)
                .map((i) => i.mbID)
                .join("\n"),
            ),
        },
      ],
    }
  );
}

const songs: Provider = (t) => {
  if (t.kind != "songs" || t.songs.length == 0) return;

  const { songs, source } = t;
  const single = songs.length == 1 ? getSong(songs[0]) : undefined;

  return [
    { type: "custom", component: AddToPlaylistSub, props: { songs: songs.map(getSong) } },
    source &&
    isPlaylist(source) && {
      type: "item",
      label: "Remove from this playlist",
      icon: MinusCircle,
      run: () => removeSongsFromPlaylist(source, songs as PlaylistItem[]),
    },
    { type: "item", label: "Add to queue", icon: ListPlus, run: () => enqueueSongs(songs.map(getSong)) },

    separator,
    single &&
    !(source && isAlbum(source)) && {
      type: "item",
      label: "Go to album",
      icon: Disc,
      run: () => router.push(linkToItem(single)),
    },
    single && goToArtist(single.artists),

    separator,
    shareSubmenu(songs.map(getSong).map((s) => ({ shareUrl: s.shareUrl, mbID: s.mbTrackID }))),
  ];
};

const containers: Provider = (t) => {
  const container = t.kind == "album" ? t.album : t.kind == "playlist" ? t.playlist : undefined;
  if (!container) return;

  const mbID = isAlbum(container) ? container.mbReleaseGroupID : undefined;

  return [
    { type: "item", label: "Play", icon: h(Play, { pack: "filled" }), run: () => playContainer(container) },

    separator,
    t.kind == "album" && goToArtist(t.album.artists),
    t.kind == "playlist" && {
      type: "item",
      label: "Delete",
      icon: Trash,
      danger: true,
      run: () => deletePlaylist(t.playlist),
    },

    separator,
    shareSubmenu([{ shareUrl: container.shareUrl, mbID: mbID }]),
  ];
};

const artists: Provider = (t) => {
  if (t.kind != "artist") return;

  const { artist } = t;

  return [shareSubmenu([{ shareUrl: artist.shareUrl, mbID: artist.mbArtistID }])];
};

const foundItems: Provider = (t) => {
  if (t.kind != "foundItem") return;

  const { item } = t;

  return [
    item.libraryId != null && {
      type: "item", label: "Open in Library", icon: AlbumCovers, run() {
        router.push({ name: item.kind == SearchResultKind.Album ? "album" : "artist", params: { id: item.libraryId! } });
      }
    },
    shareSubmenu([{ shareUrl: undefined, mbID: item.musicBrainzId }]),
  ];
}

const providers: Provider[] = [songs, containers, artists, foundItems];

export function entriesFor(target: MenuTarget): MenuEntry[] {
  const entries: MenuEntry[] = [];

  for (const entry of providers.flatMap((p) => p(target) ?? [])) {
    if (!entry) continue;

    // Drop leading and consecutive separators
    if (entry.type == "separator" && (entries.length == 0 || entries[entries.length - 1]!.type == "separator"))
      continue;

    entries.push(entry);
  }

  if (entries[entries.length - 1]?.type == "separator") entries.pop();

  return entries;
}

export function targetFor(item: LibraryItem): MenuTarget {
  if (isSong(item)) return { kind: "songs", songs: [item] };
  if (isAlbum(item)) return { kind: "album", album: item };
  if (isArtist(item)) return { kind: "artist", artist: item };
  return { kind: "playlist", playlist: item };
}
