<template>
  <div v-if="album" class="min-h-0 overflow-auto pb-50">
    <div
      class="grid grid-cols-[auto_1fr] gap-4 bg-linear-to-b from-white p-4 pt-20"
      :style="{
        '--tw-gradient-to': hslToCSS(accentColor),
        '--tw-gradient-from': hslToCSS(accentColor, accentColor[2] + 0.3),
      }"
    >
      <img
        :src="coverUrl"
        width="230"
        height="230"
        class="self-end shadow-xl"
      />

      <div class="flex flex-col">
        <h1 class="group mt-auto text-5xl font-extrabold">
          {{ album.name }}
          <FontAwesomeIcon
            :icon="faCopy"
            class="-ms-2 cursor-pointer text-lg not-group-hover:invisible"
            title="Copy album name"
            @click="copy(album.name)"
          />
        </h1>

        <h3 class="ms-1 mt-2 text-sm">
          <span class="font-bold">{{ album.artist }}</span>
          <span class="opacity-70">
            •
            {{ album.year }}
            •
            {{ album.songCount }} song{{ album.songCount === 1 ? "" : "s" }}
            •
            {{ formatDuration(album.totalSeconds) }}
          </span>
        </h3>
      </div>
    </div>

    <div
      class="to-panel bg-linear-to-b bg-size-[auto_8.75em] bg-no-repeat p-5"
      :style="{ '--tw-gradient-from': hslToCSS(accentColor, 0.15) }"
    >
      <div class="grid auto-rows-14 grid-cols-[3em_1fr_auto]">
        <div
          v-for="i in album.songCount"
          class="group contents"
          :class="{ 'pointer-events-none': !songs[i - 1] }"
          @dblclick="startPlaySong(i - 1)"
        >
          <div
            class="grid items-center rounded-l-md px-4 opacity-80 group-hover:bg-white/7"
          >
            <span class="group-hover:hidden">{{ i }}</span>
            <span
              class="-ms-1 not-group-hover:hidden"
              @click="startPlaySong(i - 1)"
            >
              <FontAwesomeIcon :icon="faPlay" size="sm" />
            </span>
          </div>
          <div class="grid items-center group-hover:bg-white/7">
            <template v-if="songs[i - 1]">{{ songs[i - 1].title }}</template>
            <div
              v-else
              class="h-3 w-8/12 animate-pulse rounded-sm bg-white/40"
            ></div>
          </div>
          <div
            class="grid items-center rounded-r-md group-hover:bg-white/7 pe-3"
          >
            <template v-if="songs[i - 1]">
              {{ formatDurationShort(songs[i - 1].duration) }}
            </template>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onUnmounted, ref, watch } from "vue";
import { Vibrant } from "node-vibrant/browser";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faCopy } from "@fortawesome/free-regular-svg-icons/faCopy";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";

import { useLibraryStore } from "@/state/library";
import { formatDuration, formatDurationShort } from "@/utils";
import { getItems, playSong } from "@/generated/commands";

const props = defineProps<{
  id: string;
}>();

const accentColor = ref<[number, number, number]>([0, 0, 0]);
const coverUrl = ref<string>();
onUnmounted(() => {
  if (coverUrl.value) URL.revokeObjectURL(coverUrl.value);
});

const library = useLibraryStore();

const album = computed(() => library.albums.get(props.id));

type Song = { id: string; title: string, duration: number };

const songs = ref<Song[]>([]);

watch(
  album,
  async (album) => {
    songs.value = [];
    if (!album) return;

    const resp = await getItems(["Audio"], [album.jellyfinId]);

    resp.Items?.sort((a, b) => (a.IndexNumber ?? 0) - (b.IndexNumber ?? 0));
    songs.value = resp.Items!.map((i) => ({
      id: i.Id!,
      title: i.Name!,
      duration: (i.RunTimeTicks ?? 0) / 10_000_000,
    }));
  },
  { immediate: true },
);

function hslToCSS(hsl: [number, number, number], luminance?: number): string {
  return `hsl(${hsl[0] * 360} ${hsl[1] * 100}% ${(luminance ?? hsl[2]) * 100}%)`;
}

watch(
  album,
  async (album) => {
    if (!album) return;

    if (coverUrl.value) URL.revokeObjectURL(coverUrl.value);
    coverUrl.value = undefined;

    const resp = await fetch(album.artUrl);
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

function copy(str: string) {
  navigator.clipboard.writeText(str);
}

async function startPlaySong(index: number) {
  const song = songs.value[index];

  if (song) await playSong(song.id);
}
</script>
