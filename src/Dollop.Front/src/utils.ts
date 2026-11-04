import { emitter, type Severity } from "./events";
import { type RouteLocationRaw, useRouter } from "vue-router";
import { type Ref, watch } from "vue";
import { LibraryController, type Album, type Song, type Playlist } from "./rpc.generated";

export type JellyfinItem = Album | Playlist | Song;
export type SongContainer = Album | Playlist;

export enum ItemKind {
  Album,
  Playlist,
}

export function formatDuration(seconds: number): string {
  const hours = Math.floor(seconds / 3600);
  const minutes = Math.floor((seconds % 3600) / 60);
  const remainingSeconds = Math.floor(seconds % 60);

  if (hours > 0) {
    return `about ${hours} h ${minutes} min`;
  } else {
    return `${minutes} min ${remainingSeconds.toFixed(0)} sec`;
  }
}

export function formatDurationShort(seconds: number): string {
  const minutes = Math.floor(seconds / 60);
  const remainingSeconds = Math.floor(seconds % 60);

  return `${minutes}:${remainingSeconds.toString().padStart(2, "0")}`;
}

export function isAlbum(item: JellyfinItem): item is Album {
  return "artists" in item;
}

export function isPlaylist(item: JellyfinItem): item is Playlist {
  return "overview" in item;
}

export async function reloadLibrary() {
  await LibraryController.refresh();

  emitter.emit("reload");
}

export function toast(message: string, severity: Severity = "info", link?: RouteLocationRaw) {
  emitter.emit("toast", { message, severity, link });
}

export function useResetScroll(el: Ref<HTMLElement | undefined>) {
  const router = useRouter();
  watch(router.currentRoute, () => {
    if (el.value) el.value.scrollTop = 0;
  });
}
