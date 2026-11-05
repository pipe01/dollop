<template>
  <div v-if="!loadingContainer && !container" class="flex h-full flex-col items-center justify-center">
    <AlertCircle size="xl" />
    <h1 class="mt-6 text-3xl font-bold">Couldn't find that {{ ItemKind[props.kind].toLocaleLowerCase() }}</h1>
    <h2 class="mt-2">Search for something else?</h2>
  </div>
  <div v-else class="min-h-0 overflow-auto pb-50">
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
        class="self-end shadow-xl rounded-md"
        @click="showEditDialog = true"
      />
      <div v-else class="size-57.5 animate-pulse rounded-md bg-white/40"></div>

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
          <Copy
            class="ms-2 inline cursor-pointer not-group-hover:invisible"
            title="Copy name"
            @click="copy(container.title, 'title')"
          />
        </h1>
        <div v-else class="h-10 w-70 animate-pulse rounded-md bg-white/40"></div>

        <h3 v-if="!loadingContainer && container" class="ms-1 mt-2 text-sm">
          <template v-if="isAlbum(container)">
            <span class="font-bold">{{ container.artists.join(", ") }}</span>
          </template>
          <span class="font-semibold opacity-70">
            <template v-if="isAlbum(container)"> • {{ container.year }} • </template>
            {{ container.songCount }} song{{ container.songCount === 1 ? "" : "s" }},
            {{ formatDuration(container.totalSeconds) }}
          </span>
        </h3>
        <div v-else class="mt-2 h-5 w-50 animate-pulse rounded-md bg-white/40"></div>
      </div>
    </div>

    <div
      class="to-panel flex flex-col bg-linear-to-b bg-size-[auto_8.75em] bg-no-repeat p-5"
      :style="{ '--tw-gradient-from': hslToCSS(accentColor, 0.15) }"
      ref="itemsContainer"
    >
      <div class="grid h-12 grid-cols-[3em_1fr_auto]">
        <div class="mb-4 grid items-center border-b border-b-white/15 px-4 text-sm text-white/75">#</div>
        <div class="mb-4 grid items-center border-b border-b-white/15 text-sm text-white/75">Title</div>
        <div class="mb-4 grid items-center justify-end border-b border-b-white/15 pe-4 text-sm text-white/75">
          <Clock size="xs" />
        </div>
      </div>

      <ContextMenuRoot v-for="i in container?.songCount ?? 15" :key="songs?.[i - 1]?.libraryID ?? ''">
        <ContextMenuTrigger>
          <div
            class="group grid h-14 grid-cols-[3em_1fr_auto] rounded-sm font-medium hover:bg-white/15 data-selected:bg-white/35"
            :class="{
              'pointer-events-none': loadingSongs,
              'rounded-b-none': selectedSongIndices.has(i),
              'rounded-t-none': selectedSongIndices.has(i - 2),
              'border-t-4 border-t-blue-500': currentDrag?.index == i - 1 && currentDrag.side == 'top',
              'border-b-4 border-b-blue-500': currentDrag?.index == i - 1 && currentDrag.side == 'bottom',
            }"
            data-song
            :data-selected="!loadingSongs && selectedSongIndices.has(i - 1) ? true : undefined"
            :data-playing="
              songs?.[i - 1] &&
              app.playerState?.current_track?.id[1] == songs[i - 1].libraryID &&
              isEqual(app.playerState.current_context, container!.libraryID)
                ? true
                : undefined
            "
            @mouseup="(e) => onItemClicked(e, i - 1)"
            @dblclick="startPlaySong(i - 1)"
            :draggable="!!container && !isAlbum(container) && !loadingSongs"
            @dragstart="(e) => onDragStart(e, i - 1)"
            @dragover="(e) => onDragOver(e, i - 1)"
            @dragend="(e) => onDragEnd(e, i - 1)"
          >
            <div class="grid items-center px-4 opacity-80">
              <span
                class="group-hover:hidden group-data-playing:text-blue-400 group-data-playing:group-data-selected:text-blue-300"
                >{{ i }}</span
              >
              <span class="-ms-1.5 not-group-hover:hidden" @click="startPlaySong(i - 1)">
                <Play pack="filled" />
              </span>
            </div>
            <div class="flex flex-col justify-center">
              <template v-if="songs?.[i - 1] && !loadingSongs">
                <div class="flex items-center">
                  <img
                    v-if="showAlbumCovers"
                    :src="app.getItemArtUrl(songs[i - 1], 40)"
                    class="me-2.5 rounded-md"
                    width="40"
                    height="40"
                  />

                  <div>
                    <p class="group-data-playing:text-blue-400 group-data-playing:group-data-selected:text-sky-300">
                      {{ songs[i - 1].title }}
                    </p>
                    <p class="text-sm text-white/70">{{ songs[i - 1].artists.join(", ") }}</p>
                  </div>
                </div>
              </template>
              <div
                v-else
                class="h-3 animate-pulse rounded-sm bg-white/40"
                :style="{ width: 100 + (Math.sin(i * 2) + 1) * 50 + 'px' }"
              ></div>
            </div>
            <div class="grid items-center pe-3 text-end font-mono text-sm text-white/70">
              <template v-if="songs?.[i - 1] && !loadingSongs">
                {{ formatDurationShort(songs[i - 1].duration) }}
              </template>
            </div>
          </div>
        </ContextMenuTrigger>
        <ContextMenuPortal>
          <ContextMenuContent class="min-w-60 rounded-sm bg-[#282828] p-1 text-sm shadow-lg shadow-black">
            <ContextMenuSub>
              <ContextMenuSubTrigger class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10">
                <Plus class="me-2 inline" size="xs" />
                Add to playlist
                <CaretRight class="ms-auto -me-1" size="sm" />
              </ContextMenuSubTrigger>
              <ContextMenuPortal>
                <ContextMenuSubContent class="w-70 rounded-sm bg-[#282828] p-1 text-sm shadow-lg shadow-black">
                  <ContextMenuPlaylistList class="p-1" @picked="(p) => addToPlaylist(p)" @create-new="createPlaylist" />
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
                <ContextMenuSubContent class="w-70 rounded-sm bg-[#282828] p-1 text-sm shadow-lg shadow-black">
                  <ContextMenuItem
                    v-for="kind in Object.keys(songs![i - 1].provider_ids).sort()"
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

  <PlaylistEditDialog
    v-if="container && !isAlbum(container)"
    v-model:open="showEditDialog"
    :playlist="container"
    @updated="onEditedPlaylist"
  />
</template>

<script setup lang="ts">
import { computed, onUnmounted, reactive, ref, useTemplateRef, watch } from "vue";
import { Vibrant } from "node-vibrant/browser";
import { computedAsync, onClickOutside, useMagicKeys, whenever } from "@vueuse/core";
import {
  ContextMenuContent,
  ContextMenuItem,
  ContextMenuPortal,
  ContextMenuRoot,
  ContextMenuSeparator,
  ContextMenuSub,
  ContextMenuSubContent,
  ContextMenuSubTrigger,
  ContextMenuTrigger,
} from "reka-ui";
import { AlertCircle, CaretRight, Clock, Copy, ListPlus, MinusCircle, Play, Plus } from "@boxicons/vue";
import { isEqual } from "lodash";
import { useRouter } from "vue-router";

import ContextMenuPlaylistList from "@/components/ContextMenuPlaylistList.vue";
import PlaylistEditDialog from "@/components/PlaylistEditDialog.vue";
import PlaylistContextMenu from "@/components/contextMenu/PlaylistContextMenu.vue";

import { formatDuration, formatDurationShort, isAlbum, isPlaylist, ItemKind, reloadLibrary, type SongContainer, toast } from "@/utils";
import { useAppStore } from "@/state/app";
import { emitter, useEmitterOn } from "@/events";
import FallbackImage from "@/components/FallbackImage.vue";
import { LibraryController, PlayerController, type Playlist } from "@/rpc.generated";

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
emitter.on("reload", () => {
  selectedSongIndices.clear();
  reloadCounter.value++;
});

const loadingContainer = ref(true);
const container = computedAsync<SongContainer | null>(
  () => {
    reloadCounter.value;

    switch (props.kind) {
      case ItemKind.Album:
        return LibraryController.lookupAlbum(props.id);
      case ItemKind.Playlist:
        return LibraryController.lookupPlaylist(props.id);
      default:
        throw "Invalid";
    }
  },
  null,
  loadingContainer,
);

const loadingSongs = ref(true);
const songs = computedAsync(
  async () => {
    reloadCounter.value;

    return reactive(await LibraryController.getContainerSongs(props.id));
  },
  null,
  loadingSongs,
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

    const resp = await fetch(app.getItemArtUrl(container!));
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

function copy(str: string, what: string) {
  navigator.clipboard.writeText(str);

  emitter.emit("toast", { message: `Copied ${what} to clipboard`, severity: "info" });
}

async function startPlaySong(index: number) {
  const song = songs.value?.[index];

  if (song) {
    PlayerController.playSong(song.libraryID);
    // TODO: play song
    // await playerSetContext(
    //   globalId.value,
    //   songs.value!.findIndex((s) => s.id[1] == song.id[1]),
    // );
  }
}

const itemsContainerEl = useTemplateRef("itemsContainer");
const selectedSongIndices = reactive(new Set<number>());
const selectedSongIds = computed(() => [...selectedSongIndices].map((i) => songs.value![i].libraryID));
const selectedSongs = computed(() => [...selectedSongIndices].map((i) => songs.value![i]));

function selectIds(ids: string[]) {
  if (!songs.value) return;

  for (const id of ids) {
    const index = songs.value.findIndex((s) => s.libraryID == id);
    if (index >= 0) selectedSongIndices.add(index);
  }
}

onClickOutside(itemsContainerEl, () => selectedSongIndices.clear(), { ignore: ["[data-reka-popper-content-wrapper]"] });

const magicKeys = useMagicKeys();
const selectAll = magicKeys["Ctrl+A"];

whenever(selectAll, () => {
  if (!songs.value) return;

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

async function addToQueue() {
  if (!songs.value) return;

  for (const songIndex of [...selectedSongIndices].sort((a, b) => a - b)) {
    const song = songs.value[songIndex];

    // TODO: play song
    // await playerEnqueueSong(song.id);
  }

  emitter.emit("toast", { message: "Added to queue", severity: "info" });
}

async function addToPlaylist(playlist: Playlist) {
  if (!songs.value) return;

  // TODO: add songs to playlist
  // await libraryDoPlaylistAction(playlist.id, { AddSongs: selectedSongIds.value });

  emitter.emit("toast", { message: `Added to ${playlist.title}`, severity: "info" });
}

async function createPlaylist() {
  if (!songs.value || selectedSongs.value.length == 0) return;

  const title = selectedSongs.value[0].title;
  // TODO: create playlist
  // const playlist = await libraryCreatePlaylist(
  //   title,
  //   selectedSongs.value.map((s) => s.id),
  // );

  // Emit reload event without clearing cache, which will only reload the playlists since the
  // backend clears that cache when creating a playlist
  emitter.emit("reload");

  // toast(`Created ${title}`, "info", { name: "playlist", params: { id: playlist.id[1] } });
}

async function removeFromPlaylist() {
  if (!songs.value || !container.value || isAlbum(container.value)) return;

  const toRemove = selectedSongIds.value;
  // TODO: remove songs from playlist
  // await libraryDoPlaylistAction(container.value.id, {
  //   RemoveSongs: [...selectedSongIndices].map((i) => songs.value![i].playlist_item_id!),
  // });

  container.value = { ...container.value, songCount: container.value.songCount - toRemove.length };
  // songs.value = songs.value.filter((s) => !toRemove.includes(s.id[1]));

  selectedSongIndices.clear();
}

const currentDrag = ref<{ index: number; side: "top" | "bottom"; ghostEl: HTMLElement } | null>(null);

function onDragStart(e: DragEvent, index: number) {
  if (!selectedSongIndices.has(index)) {
    selectedSongIndices.clear();
    selectedSongIndices.add(index);
  }

  e.dataTransfer?.items.add(String(index), "application/song");

  const song = songs.value![index];
  const tooltip =
    selectedSongIndices.size == 1 ? `${song.title} • ${song.artists[0]}` : `${selectedSongIndices.size} items`;
  e.dataTransfer?.items.add(tooltip, "text/plain");

  const preview = document.createElement("div");
  preview.className = "bg-[#3b3b3b] text-white p-2 inline-block opacity-50 max-w-50";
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

async function onDragEnd(_e: DragEvent, _index: number) {
  if (!currentDrag.value || !songs.value) return;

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

  document.body.removeChild(currentDrag.value.ghostEl);
  currentDrag.value = null;
}

const providerIdNames: Record<string, string> = {
  MusicBrainzAlbum: "MusicBrainz album ID",
  MusicBrainzAlbumArtist: "MusicBrainz album artist ID",
  MusicBrainzArtist: "MusicBrainz artist ID",
  MusicBrainzRecording: "MusicBrainz recording ID",
  MusicBrainzReleaseGroup: "MusicBrainz release group ID",
  MusicBrainzTrack: "MusicBrainz track ID",
};

function toClipboard(kind: string) {
  // TODO: copy external IDs to clipboard
  // const ids = selectedSongs.value.map((s) => s.provider_ids[kind]).filter(Boolean);
  // const data = ids.join("\n");

  // navigator.clipboard.writeText(data);

  // emitter.emit("toast", { message: `Copied to clipboard`, severity: "info" });
}

const showEditDialog = ref(false);

async function onEditedPlaylist() {
  await reloadLibrary();
}

useEmitterOn("deleted", item => {
  if (item.libraryID == container.value?.libraryID) {
    router.push("/home");
  }
})
</script>
