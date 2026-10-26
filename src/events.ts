import mitt, { Emitter, Handler } from "mitt";
import { onUnmounted } from "vue";
import { RouteLocationRaw } from "vue-router";
import { Playlist } from "./generated/types";
import { JellyfinItem } from "./utils";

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
  deleted: JellyfinItem;
};

export const emitter: Emitter<Events> = mitt<Events>();

export function useEmitterOn<Key extends keyof Events>(type: Key, handler: Handler<Events[Key]>) {
  emitter.on(type, handler);
  onUnmounted(() => emitter.off(type, handler));
}
