import { emitter, type Severity } from "./events";
import { type RouteLocationRaw, useRouter } from "vue-router";
import { computed, type MaybeRefOrGetter, onUnmounted, ref, type Ref, toValue, watch } from "vue";
import {
  LibraryController,
  type Album,
  type Song,
  type Playlist,
  type Artist,
  type PlaylistItem,
} from "./rpc.generated";
import type { Emitter, EventType, Handler } from "mitt";
import { useDebounceFn, useElementSize } from "@vueuse/core";
import type { ComponentExposed } from "vue-component-type-helpers";
import type { ScrollAreaVirtualizer } from "reka-ui";
import { useFinderStore } from "./state/finder";
import { chunk } from "lodash";

export type LibraryItem = Album | Playlist | Song | Artist;
export type SongContainer = Album | Playlist;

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

export function isAlbum(item: LibraryItem): item is Album {
  return "mbReleaseGroupID" in item;
}

export function isPlaylist(item: LibraryItem): item is Playlist {
  return "overview" in item;
}

export function isSong(item: LibraryItem): item is Song {
  return "mbTrackID" in item;
}

export function isArtist(item: LibraryItem): item is Artist {
  return "mbArtistID" in item;
}

export function getSong(item: Song | PlaylistItem): Song {
  return "itemID" in item ? item.song : item;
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

export function linkToItem(item: LibraryItem): RouteLocationRaw {
  if (isAlbum(item)) return { name: "album", params: { id: item.id } };
  if (isSong(item)) return { name: "album", params: { id: item.albumID } }; // TODO: link to album with song selected
  if (isPlaylist(item)) return { name: "playlist", params: { id: item.id } };
  if (isArtist(item)) return { name: "artist", params: { id: item.id } };

  throw new Error(`Unknown item type: ${JSON.stringify(item)}`);
}

const reloadCounter = ref(0);
emitter.on("reload", () => reloadCounter.value++);

export type PageFetcher<T> = (start: number, limit: number) => Promise<{ page: T[]; total: number }>;

export function useVirtualizedPages<T>(
  virtualizerElement: MaybeRefOrGetter<ComponentExposed<typeof ScrollAreaVirtualizer> | null | undefined>,
  fetcher: PageFetcher<T>,
  {
    pageSize = 50,
    placeholderCount = 20,
    divider = 1,
  }: { pageSize?: number; placeholderCount?: number; divider?: MaybeRefOrGetter<number> } = {},
) {
  const virtualizer = () => toValue(virtualizerElement)?.virtualizer;
  const placeholders = (c = placeholderCount) => Array.from<T | undefined>({ length: c });

  const requestedPages = new Set<number>();
  const items = ref<(T | undefined)[]>(placeholders());
  const loadCounter = ref(0);

  async function loadPage(page: number) {
    if (requestedPages.has(page)) return;
    requestedPages.add(page);

    loadCounter.value++;
    const generation = reloadCounter.value;
    try {
      const { page: pageItems, total } = await fetcher(page * pageSize, pageSize);
      if (generation != reloadCounter.value) return;

      items.value.length = total;
      pageItems.forEach((item, i) => (items.value[page * pageSize + i] = item as any));
    } catch (e) {
      if (generation == reloadCounter.value) requestedPages.delete(page);
      throw e;
    } finally {
      loadCounter.value--;
    }
  }

  function loadVisiblePages() {
    const items = virtualizer()?.getVirtualIndexes() ?? [];
    if (!items.length) {
      loadPage(0);
      return;
    }

    const dividerValue = toValue(divider);
    const firstVisiblePage = Math.floor((dividerValue * items[0]) / pageSize);
    const lastVisiblePage = Math.floor((dividerValue * items[items.length - 1]) / pageSize);

    for (let page = firstVisiblePage; page <= lastVisiblePage; page++) {
      loadPage(page);
    }
  }

  const loadVisiblePagesDebounced = useDebounceFn(loadVisiblePages, 100);
  watch(
    () => {
      const items = virtualizer()?.getVirtualIndexes() ?? [];
      return items.length ? [items[0], items[items.length - 1]] : [];
    },
    () => (requestedPages.size == 0 ? loadVisiblePages() : loadVisiblePagesDebounced()),
    { immediate: true },
  );

  return {
    items,
    isLoading: computed(() => loadCounter.value > 0),
    reset() {
      requestedPages.clear();
      items.value = placeholders(Math.max(items.value.length, placeholderCount));
      loadVisiblePages();
    },
    resetWithoutClearing() {
      requestedPages.clear();
      loadVisiblePages();
    },
  };
}

export function useVirtualizedRows<T>(
  virtualizerElement: MaybeRefOrGetter<ComponentExposed<typeof ScrollAreaVirtualizer> | null | undefined>,
  fetcher: PageFetcher<T>,
  { widthEstimate, maxColumns, containerElement, pageSize }: { widthEstimate: number; maxColumns: number; containerElement: MaybeRefOrGetter<HTMLElement>; pageSize?: number; }
) {
  const containerSize = useElementSize(containerElement);

  const columnCount = computed(() => Math.max(1, Math.min(maxColumns, Math.ceil(containerSize.width.value / widthEstimate))));
  const { items, ...virt } = useVirtualizedPages(
    virtualizerElement,
    fetcher,
    { pageSize, divider: columnCount },
  );

  const rows = computed(() => chunk(items.value, columnCount.value));

  return { rows, columnCount, ...virt }
}

type Mode = "library" | "find";

export function useCurrentMode(): Ref<Mode> {
  const router = useRouter();
  const finder = useFinderStore();

  return computed({
    get() {
      return router.currentRoute.value.fullPath.startsWith("/find") ? "find" : "library";
    },
    set(mode) {
      if (mode == "library") {
        router.push("/");
      } else {
        router.push(finder.isConnected ? "/find/home" : "/find");
      }
    }
  });
}

export function urlForResource(id: string): string;
export function urlForResource(id: string | undefined): string | undefined;
export function urlForResource(id: string | null | undefined): string | null | undefined;
export function urlForResource(id: string | null | undefined) {
  return id && `appres://${id}`;
}
