<template>
  <div class="relative size-full" :style="{ backgroundColor: hslToCSS(color, 0.206) }">
    <ScrollingContainer class="flex size-full flex-col items-center px-10 py-[30vh]" as-child>
      <div class="w-full max-w-[1920px]">
        <template v-if="lyrics">
          <p
            v-for="(line, index) in lyrics.lines"
            class="py-[0.5em] text-2xl font-extrabold text-white/75 transition-colors data-current:text-white data-seen:text-white/38 data-synced:cursor-pointer data-synced:decoration-from-font data-synced:underline-offset-4 data-synced:hover:text-white data-synced:hover:underline md:text-3xl lg:text-4xl xl:text-5xl 2xl:text-6xl"
            :data-current="index == currentLineIndex ? true : undefined"
            :data-synced="hasTimestamps ? true : undefined"
            :data-seen="currentLineIndex != null && index < currentLineIndex ? true : undefined"
            :ref="(el) => (lineElements[index] = el as HTMLElement)"
            @click="() => seekToLine(index)"
          >
            {{ line }}
          </p>
        </template>
      </div>
    </ScrollingContainer>

    <div class="pointer-events-none absolute bottom-3 flex w-full justify-center">
      <button
        v-if="currentLineIndex != null && !isCurrentLineVisible"
        class="pointer-events-auto origin-center cursor-pointer rounded-full bg-white px-6 py-3 text-sm font-bold text-black duration-100 hover:not-active:scale-106 active:brightness-90"
        @click="() => scrollToLine(currentLineIndex!, true)"
      >
        <Equalizer class="inline" />
        Sync
      </button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, reactive, watch } from "vue";
import { computedAsync, useElementVisibility } from "@vueuse/core";

import { useAppStore } from "@/state/app";
import { LibraryController, PlayerController } from "@/rpc.generated";
import ScrollingContainer from "@/components/ScrollingContainer.vue";
import { Equalizer } from "@boxicons/vue";
import { hslToCSS, useVibrantColor } from "@/vibrant";

const app = useAppStore();

const lineElements = reactive<HTMLElement[]>([]);

const songId = computed(() => app.playerState?.song?.id);
const lyrics = computedAsync(async (onCancel) => {
  const controller = new AbortController();
  onCancel(() => controller.abort());

  if (songId.value) return await LibraryController.getLyrics(songId.value, { abort: controller.signal });
  return null;
});

const currentLineIndex = computed(() => {
  if (!lyrics.value?.timestamps) return null;

  const idx = lyrics.value.timestamps.findLastIndex((t) => t <= app.playerPosition.time);
  return idx >= 0 ? idx : null;
});

const hasTimestamps = computed(() => currentLineIndex.value == null || !!lyrics.value?.timestamps);

const isCurrentLineVisible = useElementVisibility(
  computed(() => (currentLineIndex.value != null ? lineElements[currentLineIndex.value] : null)),
  { threshold: 0.8 },
);

function scrollToLine(index: number, force = false, smooth = true) {
  force ||= !currentLineIndex.value || index != currentLineIndex.value + 1;

  if (force || isCurrentLineVisible.value)
    lineElements?.[Math.max(0, index)]?.scrollIntoView({ behavior: smooth ? "smooth" : "instant", block: "center" });
}
watch(currentLineIndex, (line) => {
  scrollToLine(line ?? 0);
});

function seekToLine(index: number) {
  if (lyrics.value?.timestamps?.[index]) PlayerController.seek(lyrics.value.timestamps[index]);
}

watch(lyrics, () => {
  nextTick(() => {
    if (currentLineIndex.value != null) scrollToLine(currentLineIndex.value, true, false);
  });
});

const color = useVibrantColor(computed(() => app.playerState?.song?.primaryImage.thumbnail));
</script>
