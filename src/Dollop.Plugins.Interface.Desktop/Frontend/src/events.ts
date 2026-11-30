import mitt, { type Emitter, type Handler } from "mitt";
import { onUnmounted } from "vue";
import type { RouteLocationRaw } from "vue-router";
import type { LibraryItem } from "./utils";
import type { Playlist, Song } from "./rpc.generated";

export type Severity = "info" | "error";
export type Toast = {
  severity: Severity;
  message: string;
  duration?: number;
  link?: RouteLocationRaw;
};

type Events = {
  toast: Toast;
  reload: void;
  newPlaylist: Playlist;
  deleted: LibraryItem;
  removedFromPlaylist: { playlist: Playlist; songs: Song[] };
};

export const emitter: Emitter<Events> = mitt<Events>();

export function useEmitterOn<Key extends keyof Events>(type: Key, handler: Handler<Events[Key]>) {
  emitter.on(type, handler);
  onUnmounted(() => emitter.off(type, handler));
}
