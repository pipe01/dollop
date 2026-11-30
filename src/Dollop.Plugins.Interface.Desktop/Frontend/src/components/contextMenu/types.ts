import type { Component } from "vue";
import type { Album, Playlist, Song } from "@/rpc.generated";
import type { SongContainer } from "@/utils";

/** What a context menu was opened on. */
export type MenuTarget =
  | {
      kind: "songs";
      songs: Song[];
      /** The album or playlist the songs are being shown in, if any. */
      source?: SongContainer;
    }
  | { kind: "album"; album: Album }
  | { kind: "playlist"; playlist: Playlist };

export type MenuEntry =
  | { type: "item"; label: string; icon?: Component; danger?: boolean; run: () => unknown }
  | { type: "sub"; label: string; icon?: Component; children: MenuEntry[] }
  /** Renders an arbitrary component, for entries that need custom UI (e.g. a searchable sub menu). */
  | { type: "custom"; component: Component; props?: Record<string, unknown> }
  | { type: "separator" };
