import { Copy, Disc, ListPlus, MinusCircle, Play, Trash, User } from "@boxicons/vue";

import { router } from "@/router";
import { isAlbum, isPlaylist, isSong, linkToItem, type LibraryItem } from "@/utils";
import type { ShortArtist } from "@/rpc.generated";
import AddToPlaylistSub from "./AddToPlaylistSub.vue";
import { deletePlaylist, enqueueSongs, playContainer, removeSongsFromPlaylist } from "./operations";
import type { MenuEntry, MenuTarget } from "./types";
import { h } from "vue";

type Provider = (target: MenuTarget) => (MenuEntry | false | null | undefined)[] | undefined;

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

const songs: Provider = (t) => {
  if (t.kind != "songs" || t.songs.length == 0) return;

  const { songs, source } = t;
  const single = songs.length == 1 ? songs[0] : undefined;

  return [
    { type: "custom", component: AddToPlaylistSub, props: { songs } },
    source &&
      isPlaylist(source) && {
        type: "item",
        label: "Remove from this playlist",
        icon: MinusCircle,
        run: () => removeSongsFromPlaylist(source, songs),
      },
    { type: "item", label: "Add to queue", icon: ListPlus, run: () => enqueueSongs(songs) },

    separator,
    single &&
      !(source && isAlbum(source)) && {
        type: "item",
        label: "Go to album",
        icon: Disc,
        run: () => router.push(linkToItem(single)),
      },
    single && goToArtist(single.artists),

    {
      type: "item",
      label: "Copy MusicBrainz ID" + (single ? "" : "s"),
      icon: Copy,
      run: () => {
        navigator.clipboard.writeText(songs.map((s) => s.mbTrackID).join("\n"));
      },
    },
  ];
};

const containers: Provider = (t) => {
  const container = t.kind == "album" ? t.album : t.kind == "playlist" ? t.playlist : undefined;
  if (!container) return;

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
  ];
};

const artists: Provider = (t) => {
  if (t.kind != "artist") return;

  const artist = t.artist;

  return [
    {
      type: "item",
      label: "Copy MusicBrainz ID",
      icon: User,
      run: () => navigator.clipboard.writeText(artist.mbArtistID),
    },
  ];
};

const providers: Provider[] = [songs, containers, artists];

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
  return { kind: "playlist", playlist: item };
}
