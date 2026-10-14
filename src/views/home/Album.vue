<template>
  <div v-if="album" class="min-h-0 overflow-auto pb-50">
    <div
      class="grid grid-cols-[auto_1fr] gap-4 bg-linear-to-b from-white p-4"
      :style="{
        '--tw-gradient-to': hslToCSS(accentColor),
        '--tw-gradient-from': hslToCSS(accentColor, accentColor[2] + 0.3),
      }"
    >
      <img :src="coverUrl" width="232" height="232" class="shadow-xl" />

      <div class="flex flex-col">
        <h1 class="mt-auto text-5xl font-extrabold">{{ album.name }}</h1>

        <h3 class="ms-1 mt-2 text-sm font-bold">{{ album.artist }}</h3>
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

import { useLibraryStore } from "@/state/library";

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

watch(album, async (album) => {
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
}, { immediate: true });
</script>
