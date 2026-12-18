<template>
  <div v-if="!loadingContainer && !container" class="flex h-full flex-col items-center justify-center">
    <AlertCircle size="xl" />
    <h1 class="mt-6 text-3xl font-bold">Couldn't find that {{ LibraryItemKind[props.kind].toLocaleLowerCase() }}</h1>
    <h2 class="mt-2">Search for something else?</h2>
  </div>
  <ScrollingContainer class="pb-30">
    <ContainerHeader
      :image="container?.primaryImage"
      :loading="loadingContainer || !container"
      @image-click="showEditDialog = true"
    >
      <template v-if="container && isPlaylist(container)" #eyebrow>Playlist</template>

      <template #title>
        <ItemContextMenu v-if="container" :target="targetFor(container)">
          <span
            :class="{ 'cursor-pointer': isPlaylist(container) }"
            @click="isPlaylist(container) && (showEditDialog = true)"
          >
            {{ container.title }}
          </span>
        </ItemContextMenu>
      </template>

      <template #subtitle v-if="container">
        <ArtistNameList v-if="isAlbum(container)" class="font-bold" :artists="container.artists" />
        <span class="font-semibold opacity-70">
          <template v-if="isAlbum(container)"> • {{ container.year }} • </template>
          {{ container.songCount }} song{{ container.songCount === 1 ? "" : "s" }},
          {{ formatDuration(container.totalSeconds) }}
        </span>
      </template>

      <template #actions v-if="container">
        <BrandedButton big @click="startPlaySong(0)" />

        <button
          class="cursor-pointer text-white/70 transition duration-75 hover:not-active:scale-105 hover:not-active:text-white"
          aria-label="Show options"
        >
          <Binocular size="md" />
        </button>

        <ItemContextMenu :target="targetFor(container)" open-on-click>
          <button
            class="cursor-pointer text-white/70 transition duration-75 hover:not-active:scale-105 hover:not-active:text-white"
            aria-label="Show options"
          >
            <DotsHorizontalRounded size="md" />
          </button>
        </ItemContextMenu>
      </template>

      <div class="grid h-12 grid-cols-[3em_1fr_auto]">
        <div class="mb-4 grid items-center border-b border-b-white/15 ps-5.5 text-sm text-white/75">#</div>
        <div class="mb-4 grid items-center border-b border-b-white/15 text-sm text-white/75">Title</div>
        <div class="mb-4 grid items-center justify-end border-b border-b-white/15 pe-4 text-sm text-white/75">
          <Clock size="xs" />
        </div>
      </div>

      <div ref="itemsContainer" class="relative min-h-0">
        <ScrollAreaVirtualizer
          ref="virtualizer"
          :options="songs"
          v-slot="{ virtualItem: { index } }"
          :estimate-size="56"
        >
          <ItemContextMenu
            :key="songs[index]?.id ?? `placeholder-${index}`"
            :target="() => songsTargetFor(index)"
            :disabled="!songs[index]"
          >
            <ContainerListItem
              class="absolute inset-x-0 top-0"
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
        </ScrollAreaVirtualizer>
      </div>
    </ContainerHeader>
  </ScrollingContainer>

  <PlaylistEditDialog
    v-if="container && !isAlbum(container)"
    v-model:open="showEditDialog"
    :playlist="container"
    @updated="onEditedPlaylist"
  />
</template>

<script setup lang="ts">
import { computed, reactive, ref, useTemplateRef, watch } from "vue";
import { computedAsync, onClickOutside, useMagicKeys, whenever } from "@vueuse/core";
import { AlertCircle, Binocular, Clock, DotsHorizontalRounded } from "@boxicons/vue";
import { useRouter } from "vue-router";
import { ScrollAreaVirtualizer } from "reka-ui";
import type { ComponentExposed } from "vue-component-type-helpers";

import PlaylistEditDialog from "@/components/PlaylistEditDialog.vue";
import ItemContextMenu from "@/components/contextMenu/ItemContextMenu.vue";
import { targetFor } from "@/components/contextMenu/entries";
import type { MenuTarget } from "@/components/contextMenu/types";

import { formatDuration, isAlbum, isPlaylist, reloadLibrary, useVirtualizedPages, type SongContainer } from "@/utils";
import { useAppStore } from "@/state/app";
import { useEmitterOn } from "@/events";
import ContainerHeader from "@/components/headers/ContainerHeader.vue";
import { LibraryController, LibraryItemKind, PlayerController, type PlaylistItem, type Song } from "@/rpc.generated";
import ArtistNameList from "@/components/ArtistNameList.vue";
import ContainerListItem from "@/components/items/ContainerListItem.vue";
import BrandedButton from "@/components/BrandedButton.vue";
import ScrollingContainer from "./ScrollingContainer.vue";

const props = defineProps<{
  id: string;
  kind: LibraryItemKind;
  preselectedIndex?: number;
}>();

const router = useRouter();
const app = useAppStore();

const reloadCounter = ref(0);
useEmitterOn("reload", () => reloadCounter.value++);

const loadingContainer = ref(true);
const container = computedAsync<SongContainer | null>(
  () => {
    reloadCounter.value;

    switch (props.kind) {
      case LibraryItemKind.Album:
        return LibraryController.getAlbum(props.id);
      case LibraryItemKind.Playlist:
        return LibraryController.getPlaylist(props.id);
      default:
        throw "Invalid";
    }
  },
  null,
  loadingContainer,
);

const virtualizer = useTemplateRef<ComponentExposed<typeof ScrollAreaVirtualizer>>("virtualizer");
const { items, reset: resetSongs } = useVirtualizedPages<Song | PlaylistItem>(virtualizer, (start, limit) =>
  props.kind === LibraryItemKind.Playlist
    ? LibraryController.getPlaylistItems(props.id, start, limit)
    : LibraryController.getContainerSongs(props.id, start, limit),
);

let hasPreselected = false;
watch(container, (container) => {
  if (!hasPreselected && container && props.preselectedIndex != undefined && virtualizer.value) {
    hasPreselected = true;

    selectedSongIndices.add(props.preselectedIndex);
    virtualizer.value.virtualizer.scrollToIndex(props.preselectedIndex, { align: "center" });
  }
});

const songs = computed(() =>
  props.kind === LibraryItemKind.Playlist ? items.value.map((i) => (i as PlaylistItem)?.song) : (items.value as Song[]),
);

watch(reloadCounter, () => {
  selectedSongIndices.clear();
  resetSongs();
});

const showAlbumCovers = computed(() => container.value && !isAlbum(container.value));

function startPlaySong(index: number) {
  PlayerController.playSong(props.id, index);
}

const itemsContainerEl = useTemplateRef("itemsContainer");
const selectedSongIndices = reactive(new Set<number>());
const selectedItems = computed(() =>
  [...selectedSongIndices].map((i) => items.value[i]).filter((s): s is Song | PlaylistItem => !!s),
);

onClickOutside(itemsContainerEl, () => selectedSongIndices.clear(), { ignore: ["[data-reka-popper-content-wrapper]"] });

const magicKeys = useMagicKeys();
const selectAll = magicKeys["Ctrl+A"];

whenever(selectAll, () => {
  for (let i = 0; i < songs.value.length; i++) {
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
  const item = items.value[index];
  if (!item) return null;

  // If we right click a song that's selected, the menu is for the whole selection.
  // Otherwise, it's just for the song that was right clicked.

  const songsToUse = selectedSongIndices.has(index) ? selectedItems.value : [item];
  return { kind: "songs", songs: songsToUse, source: container.value ?? undefined };
}

useEmitterOn("removedFromPlaylist", ({ playlist, items: removed }) => {
  if (!container.value || isAlbum(container.value) || playlist.id != container.value.id) return;

  container.value = { ...container.value, songCount: container.value.songCount - removed.length };
  items.value = items.value.filter((s) => !removed.some((r) => r.itemID == (s as PlaylistItem)?.itemID));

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
  if (!currentDrag.value || props.kind != LibraryItemKind.Playlist) return;
  e.preventDefault();

  const playlistItems = items.value as PlaylistItem[];

  const selectedIndices = [...selectedSongIndices];
  selectedIndices.sort((a, b) => a - b);

  const selectedIds = selectedIndices.map((idx) => (items.value[idx] as PlaylistItem)?.itemID);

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

    const item = playlistItems[index];

    await LibraryController.movePlaylistItem(props.id, item.itemID, newIndex);

    for (let j = 0; j < selectedIndices.length; j++) {
      if (selectedIndices[j] > index && selectedIndices[j] < newIndex) {
        // Selection is in change zone, decrementing
        selectedIndices[j]--;
      }
    }

    playlistItems.splice(index, 1);
    playlistItems.splice(newIndex, 0, item);
  }

  for (const id of selectedIds) {
    const index = items.value.findIndex((i) => (i as PlaylistItem).itemID == id);
    if (index >= 0) selectedSongIndices.add(index);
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
    router.push("/");
  }
});
</script>
