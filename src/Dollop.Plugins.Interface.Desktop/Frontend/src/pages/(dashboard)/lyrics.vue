<template>
  <div ref="root" class="relative size-full" :style="{ backgroundColor: hslToCSS(color, 0.206) }">
    <ScrollingContainer class="flex size-full flex-col items-center px-10 py-[30vh]" as-child>
      <div class="w-full max-w-[1920px]">
        <ItemContextMenu
          v-if="lyrics"
          v-for="(line, index) in lines"
          :target="{ kind: 'text', text: lyrics.lines[index] }"
        >
          <p
            class="py-[0.5em] text-2xl font-extrabold text-white/75 transition-colors data-current:text-white data-seen:text-white/38 data-synced:cursor-pointer data-synced:decoration-from-font data-synced:underline-offset-4 data-synced:hover:text-white data-synced:hover:underline md:text-3xl lg:text-4xl xl:text-5xl 2xl:text-6xl"
            :data-current="index == currentLineIndex ? true : undefined"
            :data-synced="hasTimestamps ? true : undefined"
            :data-seen="currentLineIndex != null && index < currentLineIndex ? true : undefined"
            :ref="(el) => (lineElements[index] = el as HTMLElement)"
            @click="() => seekToLine(index)"
            v-html="line"
          />
        </ItemContextMenu>
      </div>
    </ScrollingContainer>

    <button
      v-if="currentLineIndex != null && !isCurrentLineVisible"
      class="absolute bottom-3 left-1/2 origin-center -translate-x-1/2 cursor-pointer rounded-full bg-white px-6 py-3 text-sm font-bold text-black duration-100 hover:not-active:scale-106 active:brightness-90"
      @click="() => scrollToLine(currentLineIndex!, true)"
    >
      <Equalizer class="inline" />
      Sync
    </button>
    <Transition
      enter-active-class="transition-opacity duration-100"
      leave-active-class="transition-opacity duration-500"
      enter-from-class="opacity-0"
      leave-to-class="opacity-0"
    >
      <div v-if="hasJapanese && (loadingKuroshiro || !isIdle)" class="absolute right-3 bottom-3 flex">
        <TextTooltip
          class="size-10 cursor-pointer rounded-full font-bold text-black duration-100 hover:not-active:scale-106 active:brightness-90"
          :class="[
            loadingKuroshiro
              ? 'pointer-events-none bg-white'
              : showFurigana
                ? 'bg-brand-500'
                : 'bg-white not-hover:border not-hover:border-white not-hover:bg-transparent not-hover:text-white not-hover:opacity-60',
          ]"
          :text="(showFurigana ? 'Hide' : 'Show') + ' furigana'"
          as-child
        >
          <button v-if="!loadingKuroshiro" @click="showFurigana = !showFurigana">か</button>
          <div v-else class="grid place-items-center">
            <LoaderDots class="animate-spin" />
          </div>
        </TextTooltip>
      </div>
    </Transition>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref, useTemplateRef, watch } from "vue";
import { computedAsync, useAsyncState, useElementVisibility, useEventListener, useTimeoutFn } from "@vueuse/core";
import Kuroshiro from "kuroshiro";
import KuromojiAnalyzer from "kuroshiro-analyzer-kuromoji";

import { useAppStore } from "@/state/app";
import { LibraryController, PlayerController } from "@/rpc.generated";
import ScrollingContainer from "@/components/ScrollingContainer.vue";
import { Equalizer, LoaderDots } from "@boxicons/vue";
import { hslToCSS, useVibrantColor } from "@/vibrant";
import TextTooltip from "@/components/TextTooltip.vue";
import ItemContextMenu from "@/components/contextMenu/ItemContextMenu.vue";

const app = useAppStore();

const lineElements = reactive<HTMLElement[]>([]);

const rootEl = useTemplateRef("root");
const isIdle = ref(false);
const { start } = useTimeoutFn(() => (isIdle.value = true), 1000);
useEventListener(rootEl, "mousemove", () => {
  isIdle.value = false;
  start();
});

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

const color = useVibrantColor(computed(() => app.playerState?.song?.primaryImage.thumbnail));

const {
  state: kuroshiro,
  executeImmediate: loadKuroshiro,
  isLoading: loadingKuroshiro,
} = useAsyncState(
  async () => {
    console.log("Loading kuroshiro dictionary");

    const ks = new Kuroshiro();
    await ks.init(new KuromojiAnalyzer({ dictPath: "https://cdn.jsdelivr.net/npm/kuromoji@0.1.2/dict/" }));
    return ks;
  },
  null,
  { immediate: false },
);

function escape(text: string) {
  return text.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
}

const hasJapanese = computed(() => lyrics.value?.lines.some(Kuroshiro.Util.hasJapanese) ?? false);
const showFurigana = ref(false);

const escapedLines = computed(() => lyrics.value?.lines.map(escape));
const lines = computedAsync(async () => {
  if (!escapedLines.value) return null;

  if (showFurigana.value) {
    if (!kuroshiro.value) {
      loadKuroshiro();
      return escapedLines.value;
    }

    return Promise.all(
      escapedLines.value.map(async (l) => {
        l = escape(l);

        if (!Kuroshiro.Util.hasJapanese(l)) return l;

        return await kuroshiro.value!.convert(l, { mode: "furigana" });
      }),
    );
  } else {
    return escapedLines.value;
  }
});

watch(
  lines,
  () => {
    if (currentLineIndex.value != null) scrollToLine(currentLineIndex.value, true, false);
  },
  { flush: "post" },
);
</script>
