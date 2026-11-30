import type { Component } from "vue";
import type { Album, Artist, Playlist, Song } from "@/rpc.generated";
import type { SongContainer } from "@/utils";

export type MenuTarget =
  | { kind: "songs"; songs: Song[]; source?: SongContainer }
  | { kind: "album"; album: Album }
  | { kind: "playlist"; playlist: Playlist }
  | { kind: "artist"; artist: Artist };

export type MenuEntry =
  | { type: "item"; label: string; icon?: Component; danger?: boolean; run: () => unknown }
  | { type: "sub"; label: string; icon?: Component; children: MenuEntry[] }
  | { type: "custom"; component: Component; props?: Record<string, unknown> }
  | { type: "separator" };
