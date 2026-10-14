<template>
  <div v-if="album" class="min-h-0 overflow-auto pb-50">
    <div
      class="grid grid-cols-[auto_1fr] gap-4 bg-linear-to-b from-white p-4"
      :style="{
        '--tw-gradient-to': hslToCSS(accentColor),
        '--tw-gradient-from': hslToCSS(accentColor, accentColor[2] + 0.3),
      }"
    >
      <img :src="coverUrl" width="230" height="230" class="shadow-xl self-end" />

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
            {{ album.songCount }} song{{ album.songCount === 1 ? '' : 's' }}
            •
            {{ formatDuration(album.totalSeconds) }}
          </span>
        </h3>
      </div>
    </div>

    <div
      class="to-panel h-30 bg-linear-to-b"
      :style="{ '--tw-gradient-from': hslToCSS(accentColor, 0.18) }"
    ></div>

    <h1>hello</h1>
  </div>
</template>

<script setup lang="ts">
import { computed, onUnmounted, ref, watch } from "vue";
import { Vibrant } from "node-vibrant/browser";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faCopy } from "@fortawesome/free-regular-svg-icons/faCopy";

import { useLibraryStore } from "@/state/library";
import { formatDuration } from "@/utils";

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
</script>
