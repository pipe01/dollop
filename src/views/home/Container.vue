<template>
  <div v-if="container" class="min-h-0 overflow-auto pb-50">
    <div
      class="grid grid-cols-[auto_1fr] gap-4 bg-linear-to-b from-white p-4 pt-20"
      :style="{
        '--tw-gradient-to': hslToCSS(accentColor),
        '--tw-gradient-from': hslToCSS(accentColor, accentColor[2] + 0.3),
      }"
    >
      <img :src="coverUrl" width="230" height="230" class="self-end shadow-xl" />

      <div class="flex flex-col justify-end">
        <span class="mb-3" v-if="!isAlbum(container)">Playlist</span>

        <h1 class="group text-5xl font-extrabold">
          {{ container.title }}
          <FontAwesomeIcon
            :icon="faCopy"
            class="-ms-2 cursor-pointer text-lg not-group-hover:invisible"
            title="Copy album name"
            @click="copy(container.title, 'album title')"
          />
        </h1>

        <h3 class="ms-1 mt-2 text-sm">
          <template v-if="isAlbum(container)">
            <span class="font-bold">{{ container.artists.join(", ") }}</span>
          </template>
          <span class="font-semibold opacity-70">
            <template v-if="isAlbum(container)"> • {{ container.year }} • </template>
            {{ container.song_count }} song{{ container.song_count === 1 ? "" : "s" }},
            {{ formatDuration(container.total_seconds) }}
          </span>
        </h3>
      </div>
    </div>

    <div
      v-if="!loadingContainer"
      class="to-panel bg-linear-to-b bg-size-[auto_8.75em] bg-no-repeat p-5"
      :style="{ '--tw-gradient-from': hslToCSS(accentColor, 0.15) }"
    >
      <div class="grid auto-rows-14 grid-cols-[3em_1fr_auto] grid-rows-[3rem]">
        <div class="mb-4 grid items-center border-b border-b-white/15 px-4 text-sm text-white/75">#</div>
        <div class="mb-4 grid items-center border-b border-b-white/15 text-sm text-white/75">Title</div>
        <div class="mb-4 grid items-center justify-end border-b border-b-white/15 pe-4 text-sm text-white/75">
          <FontAwesomeIcon :icon="faClock" />
        </div>

        <div
          v-for="i in container.song_count"
          class="group contents"
          :class="{ 'pointer-events-none': loadingSongs }"
          @dblclick="startPlaySong(i - 1)"
        >
          <div class="grid items-center rounded-l-md px-4 opacity-80 group-hover:bg-white/7">
            <span class="group-hover:hidden">{{ i }}</span>
            <span class="-ms-1 not-group-hover:hidden" @click="startPlaySong(i - 1)">
              <FontAwesomeIcon :icon="faPlay" size="sm" />
            </span>
          </div>
          <div class="flex flex-col justify-center group-hover:bg-white/7">
            <template v-if="songs && !loadingSongs">
              <div class="flex items-center">
                <img
                  v-if="showAlbumCovers"
                  :src="app.getItemArtUrl(songs[i - 1])"
                  class="me-2.5 rounded-md"
                  width="40"
                  height="40"
                />

                <div>
                  <p>{{ songs[i - 1].title }}</p>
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
          <div
            class="grid items-center rounded-r-md pe-3 text-end font-mono text-sm text-white/70 group-hover:bg-white/7"
          >
            <template v-if="songs && !loadingSongs">
              {{ formatDurationShort(songs[i - 1].duration) }}
            </template>
          </div>
        </div>
      </div>
    </div>
  </div>
  <div v-else-if="!loadingContainer" class="flex h-full flex-col items-center justify-center">
    <FontAwesomeIcon :icon="faCircleExclamation" size="4x" />
    <h1 class="mt-6 text-3xl font-bold">Couldn't find that {{ kind.toLocaleLowerCase() }}</h1>
    <h2 class="mt-2">Search for something else?</h2>
  </div>
</template>

<script setup lang="ts">
import { computed, onUnmounted, ref, watch } from "vue";
import { Vibrant } from "node-vibrant/browser";
import { computedAsync } from "@vueuse/core";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faCopy } from "@fortawesome/free-regular-svg-icons/faCopy";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";
import { faCircleExclamation } from "@fortawesome/free-solid-svg-icons/faCircleExclamation";
import { faClock } from "@fortawesome/free-regular-svg-icons/faClock";

import { formatDuration, formatDurationShort, isAlbum } from "@/utils";
import { libraryGetAlbum, libraryGetPlaylist, libraryGetSongs, playerSetContext } from "@/generated/commands";
import { useAppStore } from "@/state/app";
import { emitter } from "@/events";
import { GlobalItemId, ItemKind } from "@/generated/types";

const props = defineProps<{
  id: string;
  kind: ItemKind;
}>();

const app = useAppStore();

const accentColor = ref<[number, number, number]>([0, 0, 0]);
const coverUrl = ref<string>();
onUnmounted(() => {
  if (coverUrl.value) URL.revokeObjectURL(coverUrl.value);
});

const globalId = computed<GlobalItemId>(() => [props.kind, props.id]);

const reloadCounter = ref(0);
emitter.on("reload", () => reloadCounter.value++);

const loadingContainer = ref(true);
const container = computedAsync(
  () => {
    reloadCounter.value;

    switch (props.kind) {
      case "Album":
        return libraryGetAlbum(globalId.value);
      case "Playlist":
        return libraryGetPlaylist(globalId.value);
    }
  },
  null,
  loadingContainer,
);
const loadingSongs = ref(true);
const songs = computedAsync(
  () => {
    reloadCounter.value;

    return libraryGetSongs(globalId.value);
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
  async (album) => {
    if (!album) return;

    if (coverUrl.value) URL.revokeObjectURL(coverUrl.value);
    coverUrl.value = undefined;

    const resp = await fetch(app.getItemArtUrl(album!));
    const blob = await resp.blob();

    const dataUrl = URL.createObjectURL(blob);
    coverUrl.value = dataUrl;

    const palette = await Vibrant.from(dataUrl).getPalette();
    const hsl = palette.Vibrant?.hsl ?? [0, 0, 0];

    hsl[2] = Math.min(hsl[2], 0.25); // Limit brightness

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
    await playerSetContext(
      globalId.value,
      songs.value!.findIndex((s) => s.id[1] == song.id[1]),
    );
  }
}
</script>
