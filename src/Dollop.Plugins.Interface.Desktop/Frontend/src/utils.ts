import { emitter, type Severity } from "./events";
import { type RouteLocationRaw, useRouter } from "vue-router";
import { onUnmounted, ref, type Ref, watch } from "vue";
import { LibraryController, type Album, type Song, type Playlist } from "./rpc.generated";
import type { Emitter, EventType, Handler } from "mitt";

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
  return "mbReleaseGroupID" in item;
}

export function isPlaylist(item: JellyfinItem): item is Playlist {
  return "overview" in item;
}

export function isSong(item: JellyfinItem): item is Song {
  return "mbTrackID" in item;
}

let isReloading = false;
export async function reloadLibrary() {
  if (isReloading) return;
  isReloading = true;

  try {
    const promise = LibraryController.reload();
    emitter.emit("reload");
    await promise;
  } finally {
    isReloading = false;
  }
}

export function toast(message: string, severity: Severity = "info", link?: RouteLocationRaw) {
  emitter.emit("toast", { message, severity, link });
}

export function resetScrollOnNavigate<T extends HTMLElement>(el: Ref<T | undefined | null>) {
  const router = useRouter();
  watch(router.currentRoute, () => {
    if (el.value) el.value.scrollTop = 0;
  });
}

export function useEvent<T extends Record<EventType, unknown>, Event extends keyof T>(
  emitter: Emitter<T>,
  event: Event,
): Readonly<Ref<T[Event] | undefined>>;
export function useEvent<T extends Record<EventType, unknown>, Event extends keyof T>(
  emitter: Emitter<T>,
  event: Event,
  initialValue: T[Event],
): Readonly<Ref<T[Event]>>;
export function useEvent<T extends Record<EventType, unknown>, Event extends keyof T>(
  emitter: Emitter<T>,
  event: Event,
  initialValue?: T[Event],
): Ref<T[Event] | undefined> {
  const value = ref(initialValue);

  const handler: Handler<T[Event]> = (e) => (value.value = e);

  emitter.on(event, handler);
  onUnmounted(() => emitter.off(event, handler));

  return value as any;
}

export function linkToItem(item: JellyfinItem): RouteLocationRaw {
  if (isAlbum(item))
    return { name: "album", params: { id: item.id } };
  if (isSong(item))
    return { name: "album", params: { id: item.albumID } }; // TODO: link to album with song selected
  if (isPlaylist(item))
    return { name: "playlist", params: { id: item.id } };

  throw new Error(`Unknown item type: ${JSON.stringify(item)}`);
}
