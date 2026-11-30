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
        '--tw-gradient-to': hslToCSS(primaryImage.color),
        '--tw-gradient-from': hslToCSS(primaryImage.color, primaryImage.color[2] + 0.3),
      }"
    >
      <FallbackImage
        v-if="!loadingContainer && primaryImage.blobUrl"
        :src="primaryImage.blobUrl"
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
          <ItemContextMenu :target="targetFor(container)">
            <span
              :class="{ 'cursor-pointer': !isAlbum(container) }"
              @click="!isAlbum(container) && (showEditDialog = true)"
            >
              {{ container.title }}
            </span>
          </ItemContextMenu>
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
      :style="{ '--tw-gradient-from': hslToCSS(primaryImage.color, 0.15) }"
      ref="itemsContainer"
    >
      <div class="mb-6 flex items-stretch gap-5" v-if="container">
        <BrandedPlayButton big @click="startPlaySong(0)" />

        <ItemContextMenu :target="targetFor(container)" open-on-click>
          <button class="cursor-pointer text-white/70 hover:text-white" aria-label="Show options">
            <DotsHorizontalRounded size="md" />
          </button>
        </ItemContextMenu>
      </div>

      <div class="grid h-12 grid-cols-[3em_1fr_auto]">
        <div class="mb-4 grid items-center border-b border-b-white/15 ps-5.5 text-sm text-white/75">#</div>
        <div class="mb-4 grid items-center border-b border-b-white/15 text-sm text-white/75">Title</div>
        <div class="mb-4 grid items-center justify-end border-b border-b-white/15 pe-4 text-sm text-white/75">
          <Clock size="xs" />
        </div>
      </div>

      <div ref="rows" class="relative" :style="{ height: `${virtualizer.getTotalSize()}px` }">
        <ItemContextMenu
          v-for="{ index, start } in virtualizer.getVirtualItems()"
          :key="songs[index]?.id ?? `placeholder-${index}`"
          :target="() => songsTargetFor(index)"
          :disabled="!songs[index]"
        >
          <ContainerListItem
            class="absolute inset-x-0 top-0"
            :style="{ transform: `translateY(${start - scrollMargin}px)` }"
            :song="songs[index]"
            :index="index"
            :selected="selectedSongIndices.has(index)"
            :playing="app.playerState?.song?.id == songs[index]?.id && app.playerState?.contextID == container?.id"
            :show-album-cover="!!showAlbumCovers"
            :connected-top="selectedSongIndices.has(index - 1)"
            :connected-bottom="selectedSongIndices.has(index + 1)"
            :drop-indicator="currentDrag?.index == index ? currentDrag.side : null"
            :draggable="!!container && !isAlbum(container) && !!songs[index]"
            @play="startPlaySong(index)"
            @mouseup="(e: MouseEvent) => onItemClicked(e, index)"
            @dragstart="(e: DragEvent) => onDragStart(e, index)"
            @dragover="(e: DragEvent) => onDragOver(e, index)"
            @drop="onDrop"
            @dragend="onDragEnd"
          />
        </ItemContextMenu>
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
import { computed, reactive, ref, useTemplateRef, watch } from "vue";
import { hslToCSS, useVibrantColor } from "@/vibrant";
import { computedAsync, onClickOutside, useDebounceFn, useMagicKeys, useResizeObserver, whenever } from "@vueuse/core";
import { useVirtualizer } from "@tanstack/vue-virtual";
import { AlertCircle, Clock, DotsHorizontal, DotsHorizontalRounded } from "@boxicons/vue";
import { useRouter } from "vue-router";

import PlaylistEditDialog from "@/components/PlaylistEditDialog.vue";
import ItemContextMenu from "@/components/contextMenu/ItemContextMenu.vue";
import { targetFor } from "@/components/contextMenu/entries";
import type { MenuTarget } from "@/components/contextMenu/types";

import { formatDuration, isAlbum, ItemKind, reloadLibrary, type SongContainer } from "@/utils";
import { useAppStore } from "@/state/app";
import { emitter, useEmitterOn } from "@/events";
import FallbackImage from "@/components/FallbackImage.vue";
import { LibraryController, PlayerController, type Song } from "@/rpc.generated";
import ArtistNameList from "@/components/ArtistNameList.vue";
import ContainerListItem from "@/components/items/ContainerListItem.vue";
import BrandedPlayButton from "@/components/BrandedPlayButton.vue";

const props = defineProps<{
  id: string;
  kind: ItemKind;
}>();

const router = useRouter();
const app = useAppStore();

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

const primaryImage = useVibrantColor(computed(() => container.value?.primaryImage.full));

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

function songsTargetFor(index: number): MenuTarget | null {
  const song = songs.value[index];
  if (!song) return null;

  // If we right click a song that's selected, the menu is for the whole selection.
  // Otherwise, it's just for the song that was right clicked.

  const songsToUse = selectedSongIndices.has(index) ? selectedSongs.value : [song];
  return { kind: "songs", songs: songsToUse, source: container.value ?? undefined };
}

useEmitterOn("removedFromPlaylist", ({ playlist, songs: removed }) => {
  if (!container.value || isAlbum(container.value) || playlist.id != container.value.id) return;

  container.value = { ...container.value, songCount: container.value.songCount - removed.length };
  // songs.value = songs.value.filter((s) => !removed.some((r) => r.id == s?.id));

  selectedSongIndices.clear();
});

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
