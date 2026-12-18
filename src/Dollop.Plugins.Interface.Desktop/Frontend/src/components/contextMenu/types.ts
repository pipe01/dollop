import type { Component } from "vue";
import type { Album, Artist, FoundAlbum, FoundArtist, Playlist, PlaylistItem, SearchResult, Song } from "@/rpc.generated";
import type { SongContainer } from "@/utils";

export type MaybeMenuEntry = MenuEntry | false | null | undefined;

export type MenuTarget =
  | { kind: "text"; text: string; }
  | { kind: "songs"; songs: (Song | PlaylistItem)[]; source?: SongContainer }
  | { kind: "album"; album: Album }
  | { kind: "playlist"; playlist: Playlist }
  | { kind: "artist"; artist: Artist }
  | { kind: "searchResult", result: SearchResult }
  | { kind: "foundArtist", artist: FoundArtist }
  | { kind: "foundAlbum", album: FoundAlbum };

export type MenuEntry =
  | { type: "item"; label: string; icon?: Component; danger?: boolean; run: () => unknown }
  | { type: "sub"; label: string; icon?: Component; children: MaybeMenuEntry[] }
  | { type: "custom"; component: Component; props?: Record<string, unknown> }
  | { type: "separator" };
