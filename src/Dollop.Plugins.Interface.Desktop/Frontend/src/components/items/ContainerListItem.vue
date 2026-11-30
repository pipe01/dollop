<template>
  <div
    class="group grid h-14 grid-cols-[3em_1fr_auto] rounded-sm font-medium hover:bg-white/15 data-selected:bg-white/35"
    :class="{
      'pointer-events-none': !song,
      'rounded-t-none': connectedTop,
      'rounded-b-none': connectedBottom,
      'border-t-brand-500 border-t-4': dropIndicator == 'top',
      'border-b-brand-500 border-b-4': dropIndicator == 'bottom',
    }"
    data-song
    :data-selected="song && selected ? true : undefined"
    :data-playing="song && playing ? true : undefined"
    @dblclick="emit('play')"
  >
    <div v-if="song" class="relative flex items-center justify-center opacity-80">
      <span
        class="group-data-playing:text-brand-600 group-data-playing:group-data-selected:text-brand-300 absolute right-5 text-end group-hover:hidden group-data-selected:hidden"
      >
        {{ index + 1 }}
      </span>
      <span class="invisible ms-0.5 group-hover:visible group-data-selected:visible" @click="emit('play')">
        <Play pack="filled" size="sm" />
      </span>
    </div>
    <div v-else class="flex items-center justify-center">
      <div class="size-3 rounded-sm bg-white/40" />
    </div>

    <div class="flex min-w-0 flex-col justify-center pe-2">
      <div class="flex min-w-0 items-center">
        <template v-if="song">
          <img
            v-if="showAlbumCover"
            :src="song.primaryImage.thumbnail"
            class="me-2.5 rounded-md"
            width="40"
            height="40"
          />

          <div class="min-w-0">
            <p
              class="group-data-playing:text-brand-600 group-data-playing:group-data-selected:text-brand-300 min-w-0 truncate"
            >
              {{ song.title }}
            </p>
            <p class="truncate text-sm text-white/70">
              <ArtistNameList :artists="song.artists" />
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
      <template v-if="song">
        {{ formatDurationShort(song.duration) }}
      </template>
    </div>
  </div>
</template>

<script setup lang="ts">
import { Play } from "@boxicons/vue";

import type { Song } from "@/rpc.generated";
import { formatDurationShort } from "@/utils";
import ArtistNameList from "@/components/ArtistNameList.vue";

defineProps<{
  /** The song to display, or undefined to render a loading placeholder */
  song: Song | undefined;
  index: number;
  selected?: boolean;
  playing?: boolean;
  showAlbumCover?: boolean;
  /** Whether the previous item is also selected, so the top corners shouldn't be rounded */
  connectedTop?: boolean;
  /** Whether the next item is also selected, so the bottom corners shouldn't be rounded */
  connectedBottom?: boolean;
  dropIndicator?: "top" | "bottom" | null;
}>();

const emit = defineEmits<{
  (ev: "play"): void;
}>();
</script>
