<template>
  <div v-if="!loadingContainer && !container" class="flex h-full flex-col items-center justify-center">
    <AlertCircle size="xl" />
    <h1 class="mt-6 text-3xl font-bold">Couldn't find that {{ ItemKind[props.kind].toLocaleLowerCase() }}</h1>
    <h2 class="mt-2">Search for something else?</h2>
  </div>
  <div v-else ref="scroller" class="h-full overflow-y-auto pb-50">
    <div
      class="grid grid-cols-[auto_1fr] gap-4 bg-linear-to-b from-white p-4 pt-20"
      :style="{
        '--tw-gradient-to': hslToCSS(accentColor),
        '--tw-gradient-from': hslToCSS(accentColor, accentColor[2] + 0.3),
      }"
    >
      <FallbackImage
        v-if="!loadingContainer && coverUrl"
        :src="coverUrl"
        :width="230"
        :height="230"
        :icon-size="0.3"
        class="self-end rounded-md shadow-xl"
        @click="showEditDialog = true"
      />
      <div v-else class="size-57.5 rounded-md bg-white/40"></div>

      <div class="flex flex-col justify-end">
        <span class="mb-3" v-if="!loadingContainer && container && !isAlbum(container)">Playlist</span>

        <h1 v-if="!loadingContainer && container" class="group text-5xl font-extrabold">
          <component :is="isPlaylist(container) ? PlaylistContextMenu : 'div'" :playlist="container">
            <span
              :class="{ 'cursor-pointer': !isAlbum(container) }"
              @click="!isAlbum(container) && (showEditDialog = true)"
            >
              {{ container.title }}
            </span>
          </component>
        </h1>
        <div v-else class="h-10 w-70 rounded-md bg-white/40"></div>

        <h3 v-if="!loadingContainer && container" class="ms-1 mt-2 text-sm">
          <template v-if="isAlbum(container)">
            <ArtistNameList class="font-bold" :artists="container.artists" />
          </template>
          <span class="font-semibold opacity-70">
            <template v-if="isAlbum(container)"> • {{ container.year }} • </template>
            {{ container.songCount }} song{{ container.songCount === 1 ? "" : "s" }},
            {{ formatDuration(container.totalSeconds) }}
          </span>
        </h3>
        <div v-else class="mt-2 h-5 w-50 rounded-md bg-white/40"></div>
      </div>
    </div>

    <div
      class="to-surface flex min-h-0 flex-col bg-linear-to-b bg-size-[auto_8.75em] bg-no-repeat p-5"
      :style="{ '--tw-gradient-from': hslToCSS(accentColor, 0.15) }"
      ref="itemsContainer"
    >
      <div class="grid h-12 grid-cols-[3em_1fr_auto]">
        <div class="mb-4 grid items-center border-b border-b-white/15 ps-5.5 text-sm text-white/75">#</div>
        <div class="mb-4 grid items-center border-b border-b-white/15 text-sm text-white/75">Title</div>
        <div class="mb-4 grid items-center justify-end border-b border-b-white/15 pe-4 text-sm text-white/75">
          <Clock size="xs" />
        </div>
      </div>

      <div ref="rows" class="relative" :style="{ height: `${virtualizer.getTotalSize()}px` }">
        <ContextMenuRoot
          v-for="{ index, start } in virtualizer.getVirtualItems()"
          :key="songs[index]?.id ?? `placeholder-${index}`"
        >
          <ContextMenuTrigger>
            <div
              class="group absolute inset-x-0 top-0 grid h-14 grid-cols-[3em_1fr_auto] rounded-sm font-medium hover:bg-white/15 data-selected:bg-white/35"
              :class="{
                'pointer-events-none': !songs[index],
                'rounded-b-none': selectedSongIndices.has(index + 1),
                'rounded-t-none': selectedSongIndices.has(index - 1),
                'border-t-brand-500 border-t-4': currentDrag?.index == index && currentDrag.side == 'top',
                'border-b-brand-500 border-b-4': currentDrag?.index == index && currentDrag.side == 'bottom',
              }"
              :style="{ transform: `translateY(${start - scrollMargin}px)` }"
              data-song
              :data-selected="songs[index] && selectedSongIndices.has(index) ? true : undefined"
              :data-playing="
                songs[index] &&
                app.playerState?.song?.id == songs[index].id &&
                app.playerState.contextID == container?.id
                  ? true
                  : undefined
              "
              @mouseup="(e) => onItemClicked(e, index)"
              @dblclick="startPlaySong(index)"
              :draggable="!!container && !isAlbum(container) && !!songs[index]"
              @dragstart="(e) => onDragStart(e, index)"
              @dragover="(e) => onDragOver(e, index)"
              @drop="onDrop"
              @dragend="onDragEnd"
            >
              <div v-if="songs[index]" class="relative flex items-center justify-center opacity-80">
                <span
                  class="group-data-playing:text-brand-600 group-data-playing:group-data-selected:text-brand-300 absolute right-5 text-end group-hover:hidden group-data-selected:hidden"
                >
                  {{ index + 1 }}
                </span>
                <span
                  class="invisible ms-0.5 group-hover:visible group-data-selected:visible"
                  @click="startPlaySong(index)"
                >
                  <Play pack="filled" size="sm" />
                </span>
              </div>
              <div v-else class="flex items-center justify-center">
                <div class="size-3 rounded-sm bg-white/40" />
              </div>

              <div class="flex min-w-0 flex-col justify-center pe-2">
                <div class="flex min-w-0 items-center">
                  <template v-if="songs[index]">
                    <img
                      v-if="showAlbumCovers"
                      :src="songs[index].primaryImage.thumbnail"
                      class="me-2.5 rounded-md"
                      width="40"
                      height="40"
                    />

                    <div class="min-w-0">
                      <p
                        class="group-data-playing:text-brand-600 group-data-playing:group-data-selected:text-brand-300 min-w-0 truncate"
                      >
                        {{ songs[index].title }}
                      </p>
                      <p class="truncate text-sm text-white/70">
                        <ArtistNameList :artists="songs[index].artists" />
                      </p>
                    </div>
                  </template>
                  <template v-else>
                    <div class="me-4 size-10 bg-white/30" />

                    <div>
                      <div
                        class="mb-2 h-2.5 rounded-sm bg-white/30"
                        :style="{ width: 100 + (Math.sin((index + 1) * 2) + 1) * 50 + 'px' }"
                      />
                      <div
                        class="h-2.5 rounded-sm bg-white/30"
                        :style="{ width: 40 + (Math.sin((index + 1) * 3) + 1) * 30 + 'px' }"
                      />
                    </div>
                  </template>
                </div>
              </div>
              <div class="grid items-center pe-3 text-end font-mono text-sm text-white/70">
                <template v-if="songs[index]">
                  {{ formatDurationShort(songs[index].duration) }}
                </template>
              </div>
            </div>
          </ContextMenuTrigger>
          <ContextMenuPortal>
            <ContextMenuContent class="bg-surface-raised min-w-60 rounded-sm p-1 text-sm shadow-lg shadow-black">
              <ContextMenuSub>
                <ContextMenuSubTrigger class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10">
                  <Plus class="me-2 inline" size="xs" />
                  Add to playlist
                  <CaretRight class="ms-auto -me-1" size="sm" />
                </ContextMenuSubTrigger>
                <ContextMenuPortal>
                  <ContextMenuSubContent class="bg-surface-raised w-70 rounded-sm p-1 text-sm shadow-lg shadow-black">
                    <ContextMenuPlaylistList
                      class="p-1"
                      @picked="(p) => addToPlaylist(p)"
                      @create-new="createPlaylist"
                    />
                  </ContextMenuSubContent>
                </ContextMenuPortal>
              </ContextMenuSub>

              <ContextMenuItem
                v-if="container && !isAlbum(container)"
                class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10"
                @select="removeFromPlaylist"
              >
                <MinusCircle class="me-2 inline" size="xs" />
                Remove from this playlist
              </ContextMenuItem>

              <ContextMenuItem
                class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10"
                @select="addToQueue"
              >
                <ListPlus class="me-2 inline" size="xs" />
                Add to queue
              </ContextMenuItem>

              <!-- <ContextMenuSeparator class="my-2 border-b border-white/20" />

              <ContextMenuSub>
                <ContextMenuSubTrigger class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10">
                  <Copy class="me-2 inline" size="xs" />
                  Copy
                  <CaretRight class="ms-auto -me-1" size="sm" />
                </ContextMenuSubTrigger>
                <ContextMenuPortal>
                  <ContextMenuSubContent class="w-70 rounded-sm bg-surface-raised p-1 text-sm shadow-lg shadow-black">
                    <ContextMenuItem
                      v-for="kind in Object.keys(songs![index].provider_ids).sort()"
                      class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10"
                      @select="toClipboard(kind)"
                    >
                      {{ providerIdNames[kind] ?? kind }}
                    </ContextMenuItem>
                  </ContextMenuSubContent>
                </ContextMenuPortal>
              </ContextMenuSub> -->
            </ContextMenuContent>
          </ContextMenuPortal>
        </ContextMenuRoot>
      </div>
    </div>
  </div>

  <PlaylistEditDialog
    v-if="container && !isAlbum(container)"
    v-model:open="showEditDialog"
    :playlist="container"
    @updated="onEditedPlaylist"
  />
</template>

<script setup lang="ts">
import { computed, onUnmounted, reactive, ref, useTemplateRef, watch } from "vue";
import { Vibrant } from "@/vibrant";
import { computedAsync, onClickOutside, useDebounceFn, useMagicKeys, useResizeObserver, whenever } from "@vueuse/core";
import { useVirtualizer } from "@tanstack/vue-virtual";
import {
  ContextMenuContent,
  ContextMenuItem,
  ContextMenuPortal,
  ContextMenuRoot,
  ContextMenuSub,
  ContextMenuSubContent,
  ContextMenuSubTrigger,
  ContextMenuTrigger,
} from "reka-ui";
import { AlertCircle, CaretRight, Clock, ListPlus, MinusCircle, Play, Plus } from "@boxicons/vue";
import { useRouter } from "vue-router";

import ContextMenuPlaylistList from "@/components/ContextMenuPlaylistList.vue";
import PlaylistEditDialog from "@/components/PlaylistEditDialog.vue";
import PlaylistContextMenu from "@/components/contextMenu/PlaylistContextMenu.vue";

import {
  formatDuration,
  formatDurationShort,
  isAlbum,
  isPlaylist,
  ItemKind,
  reloadLibrary,
  type SongContainer,
} from "@/utils";
import { useAppStore } from "@/state/app";
import { emitter, useEmitterOn } from "@/events";
import FallbackImage from "@/components/FallbackImage.vue";
import { LibraryController, PlayerController, SongQueueController, type Playlist, type Song } from "@/rpc.generated";
import ArtistNameList from "@/components/ArtistNameList.vue";

const props = defineProps<{
  id: string;
  kind: ItemKind;
}>();

const router = useRouter();
const app = useAppStore();

const defaultAccentColor = [0, 0, 0.2] as [number, number, number];

const accentColor = ref(defaultAccentColor);
const coverUrl = ref<string>();
onUnmounted(() => {
  if (coverUrl.value) URL.revokeObjectURL(coverUrl.value);
});

const reloadCounter = ref(0);
useEmitterOn("reload", () => reloadCounter.value++);
watch(
  () => props.id,
  () => reloadCounter.value++,
);

const loadingContainer = ref(true);
const container = computedAsync<SongContainer | null>(
  () => {
    reloadCounter.value;

    switch (props.kind) {
      case ItemKind.Album:
        return LibraryController.getAlbum(props.id);
      case ItemKind.Playlist:
        return LibraryController.getPlaylist(props.id);
      default:
        throw "Invalid";
    }
  },
  null,
  loadingContainer,
);

const songsPerPage = 15;
const songs = ref<(Song | undefined)[]>([]);
const songTotal = ref<number>();
const requestedPages = new Set<number>();

function resetSongs() {
  requestedPages.clear();
  songs.value = [];
  songTotal.value = undefined;
}

watch(reloadCounter, () => {
  selectedSongIndices.clear();
  resetSongs();
  loadVisiblePages();
});

async function loadPage(page: number) {
  if (requestedPages.has(page)) return;
  requestedPages.add(page);

  const generation = reloadCounter.value;
  try {
    const { page: items, total } = await LibraryController.getContainerSongs(
      props.id,
      page * songsPerPage,
      songsPerPage,
    );
    if (generation != reloadCounter.value) return;

    songTotal.value = total;
    songs.value.length = total;
    for (let i = 0; i < items.length; i++) {
      songs.value[page * songsPerPage + i] = items[i];
    }
  } catch (e) {
    if (generation == reloadCounter.value) requestedPages.delete(page);
    throw e;
  }
}

const songCount = computed(() => songTotal.value ?? container.value?.songCount ?? 15);

const scrollerEl = useTemplateRef("scroller");
const rowsEl = useTemplateRef("rows");

// Distance from the top of the scroll container to the first row, since the header scrolls along with the list
const scrollMargin = ref(0);
function updateScrollMargin() {
  if (!scrollerEl.value || !rowsEl.value) return;

  scrollMargin.value =
    rowsEl.value.getBoundingClientRect().top -
    scrollerEl.value.getBoundingClientRect().top +
    scrollerEl.value.scrollTop;
}
useResizeObserver(scrollerEl, updateScrollMargin);
useResizeObserver(() => scrollerEl.value?.firstElementChild as HTMLElement | undefined, updateScrollMargin);

const virtualizer = useVirtualizer(
  computed(() => ({
    count: songCount.value,
    getScrollElement: () => scrollerEl.value,
    estimateSize: () => 56,
    overscan: 10,
    scrollMargin: scrollMargin.value,
  })),
);

function loadVisiblePages() {
  const items = virtualizer.value.getVirtualIndexes();
  if (!items.length) {
    loadPage(0);
    return;
  }

  const firstVisiblePage = Math.floor(items[0] / songsPerPage);
  const lastVisiblePage = Math.floor(items[items.length - 1] / songsPerPage);

  for (let page = firstVisiblePage; page <= lastVisiblePage; page++) {
    loadPage(page);
  }
}

const loadVisiblePagesDebounced = useDebounceFn(loadVisiblePages, 100);
watch(
  () => {
    const items = virtualizer.value.getVirtualIndexes();
    return items.length ? `${items[0]}-${items[items.length - 1]}` : "";
  },
  () => (requestedPages.size == 0 ? loadVisiblePages() : loadVisiblePagesDebounced()),
  { immediate: true },
);

const showAlbumCovers = computed(() => container.value && !isAlbum(container.value));

function hslToCSS(hsl: [number, number, number], luminance?: number): string {
  return `hsl(${hsl[0] * 360} ${hsl[1] * 100}% ${(luminance ?? hsl[2]) * 100}%)`;
}

watch(
  container,
  async (container) => {
    if (!container) return;

    if (coverUrl.value) URL.revokeObjectURL(coverUrl.value);
    coverUrl.value = undefined;

    if (!container!.primaryImage.full) return;

    const resp = await fetch(container!.primaryImage.full);
    const blob = await resp.blob();

    const dataUrl = URL.createObjectURL(blob);
    coverUrl.value = dataUrl;

    const palette = await Vibrant.from(dataUrl).getPalette();
    const hsl = palette.Vibrant?.hsl ?? [0, 0, 0];

    hsl[2] = Math.max(0.15, Math.min(0.25, hsl[2])); // Clamp brightness

    accentColor.value = hsl;
  },
  { immediate: true },
);

function startPlaySong(index: number) {
  PlayerController.playSong(props.id, index);
}

const itemsContainerEl = useTemplateRef("itemsContainer");
const selectedSongIndices = reactive(new Set<number>());
const selectedSongs = computed(() => [...selectedSongIndices].map((i) => songs.value[i]).filter((s): s is Song => !!s));
const selectedSongIds = computed(() => selectedSongs.value.map((s) => s.id));

function selectIds(ids: string[]) {
  for (const id of ids) {
    const index = songs.value.findIndex((s) => s?.id == id);
    if (index >= 0) selectedSongIndices.add(index);
  }
}

onClickOutside(itemsContainerEl, () => selectedSongIndices.clear(), { ignore: ["[data-reka-popper-content-wrapper]"] });

const magicKeys = useMagicKeys();
const selectAll = magicKeys["Ctrl+A"];

whenever(selectAll, () => {
  for (let i = 0; i < songCount.value; i++) {
    selectedSongIndices.add(i);
  }
});

function onItemClicked(e: MouseEvent, index: number) {
  if (e.button == 0) {
    if (e.shiftKey && selectedSongIndices.size > 0) {
      let startIndex = Math.max(...[...selectedSongIndices].filter((i) => i < index));
      if (startIndex < 0) {
        startIndex = index;
        index = Math.min(...selectedSongIndices);
      }

      for (let i = startIndex; i <= index; i++) {
        selectedSongIndices.add(i);
      }
    } else {
      if (!e.ctrlKey) {
        selectedSongIndices.clear();
        selectedSongIndices.add(index);
      } else {
        if (selectedSongIndices.has(index)) {
          selectedSongIndices.delete(index);
        } else {
          selectedSongIndices.add(index);
        }
      }
    }
  } else if (e.button == 2) {
    if (!selectedSongIndices.has(index)) {
      selectedSongIndices.clear();
    }

    selectedSongIndices.add(index);
  }
}

async function addToQueue() {
  for (const songIndex of [...selectedSongIndices].sort((a, b) => a - b)) {
    const song = songs.value[songIndex];
    if (!song) continue;

    await SongQueueController.enqueue(song.id);
  }

  emitter.emit("toast", { message: "Added to queue", severity: "info" });
}

async function addToPlaylist(playlist: Playlist) {
  if (selectedSongs.value.length == 0) return;

  // TODO: add songs to playlist
  // await libraryDoPlaylistAction(playlist.id, { AddSongs: selectedSongIds.value });

  emitter.emit("toast", { message: `Added to ${playlist.title}`, severity: "info" });
}

async function createPlaylist() {
  if (selectedSongs.value.length == 0) return;

  // const title = selectedSongs.value[0].title;
  // TODO: create playlist
  // const playlist = await libraryCreatePlaylist(
  //   title,
  //   selectedSongs.value.map((s) => s.id),
  // );

  // Emit reload event without clearing cache, which will only reload the playlists since the
  // backend clears that cache when creating a playlist
  emitter.emit("reload");

  // toast(`Created ${title}`, "info", { name: "playlist", params: { id: playlist.id } });
}

async function removeFromPlaylist() {
  if (!container.value || isAlbum(container.value)) return;

  const toRemove = selectedSongIds.value;
  // TODO: remove songs from playlist
  // await libraryDoPlaylistAction(container.value.id, {
  //   RemoveSongs: [...selectedSongIndices].map((i) => songs.value![i].playlist_item_id!),
  // });

  container.value = { ...container.value, songCount: container.value.songCount - toRemove.length };
  // songs.value = songs.value.filter((s) => !toRemove.includes(s.id));

  selectedSongIndices.clear();
}

const currentDrag = ref<{ index: number; side: "top" | "bottom"; ghostEl: HTMLElement } | null>(null);

function onDragStart(e: DragEvent, index: number) {
  if (!selectedSongIndices.has(index)) {
    selectedSongIndices.clear();
    selectedSongIndices.add(index);
  }

  e.dataTransfer?.items.add(String(index), "application/song");

  const song = songs.value[index]!;
  const tooltip =
    selectedSongIndices.size == 1
      ? `${song.title} • ${song.artists.map((a) => a.name)[0]}`
      : `${selectedSongIndices.size} items`;
  e.dataTransfer?.items.add(tooltip, "text/plain");

  const preview = document.createElement("div");
  preview.className = "bg-control text-white p-2 inline-block opacity-50 max-w-50";
  preview.textContent = tooltip;
  document.body.appendChild(preview);

  e.dataTransfer!.setDragImage(preview, -15, 0);

  currentDrag.value = {
    index,
    side: "top",
    ghostEl: preview,
  };
}

function onDragOver(e: DragEvent, index: number) {
  if (!currentDrag.value) return;

  e.preventDefault();

  e.dataTransfer!.dropEffect = "move";

  const targetRect = (e.target as HTMLElement).closest("[data-song]")!.getBoundingClientRect();
  const offsetY = e.clientY - targetRect.y;

  let side: "top" | "bottom" = "bottom";
  if (offsetY < targetRect.height / 2) {
    if (index > 0) index--;
    else side = "top";
  }

  currentDrag.value.index = index;
  currentDrag.value.side = side;
}

async function onDrop(e: DragEvent) {
  if (!currentDrag.value) return;
  e.preventDefault();

  const selectedIndices = [...selectedSongIndices];
  selectedIndices.sort((a, b) => a - b);

  const selectedIds = [...selectedSongIds.value];

  const startTargetIndex = currentDrag.value.index + (currentDrag.value.side == "bottom" ? 1 : 0);
  console.log(`Moving to ${startTargetIndex}`);

  selectedSongIndices.clear();

  let currentTargetIndex = startTargetIndex;
  let actualMoves = 0;
  for (let i = 0; i < selectedIndices.length; i++) {
    const index = selectedIndices[i];
    let newIndex = currentTargetIndex;

    if (newIndex > index) newIndex--;
    else currentTargetIndex++;

    if (newIndex == index) continue;
    actualMoves++;

    console.log(`Moving index ${index} to ${newIndex}`);

    const song = songs.value[index];

    // TODO: move playlist song
    // await libraryDoPlaylistAction(container.value!.id, {
    //   MoveSong: [song.playlist_item_id!, newIndex],
    // });

    for (let j = 0; j < selectedIndices.length; j++) {
      if (selectedIndices[j] > index && selectedIndices[j] < newIndex) {
        console.log(`  Selection at ${selectedIndices[j]} is in change zone, decrementing`);
        selectedIndices[j]--;
      }
    }

    songs.value.splice(index, 1);
    songs.value.splice(newIndex, 0, song);
  }

  selectIds(selectedIds);

  if (actualMoves > 0) {
    emitter.emit("toast", {
      message: `Moved ${actualMoves} item${actualMoves == 1 ? "" : "s"}`,
      severity: "info",
      duration: 1000,
    });
  }
}

function onDragEnd() {
  if (!currentDrag.value) return;

  document.body.removeChild(currentDrag.value.ghostEl);
  currentDrag.value = null;
}

const showEditDialog = ref(false);

async function onEditedPlaylist() {
  await reloadLibrary();
}

useEmitterOn("deleted", (item) => {
  if (item.id == container.value?.id) {
    router.push("/home");
  }
});
</script>
