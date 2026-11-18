<template>
  <div
    class="group grid cursor-pointer grid-cols-[auto_1fr] items-center gap-3 rounded-md p-2 font-medium hover:bg-white/6 active:hover:bg-black"
    :data-playing="isPlaying ? true : undefined"
    active-class="bg-white/10 hover:bg-white/25! active:hover:bg-white/30!"
    data-testid="sidebar-album"
  >
    <div class="relative size-12 overflow-hidden rounded-md">
      <FallbackImage class="size-full object-cover" :width="48" :height="48" :src="app.getItemArtUrl(item, 48)" />

      <div class="absolute inset-0 flex items-center justify-center bg-black/40 not-group-hover:invisible">
        <Play pack="filled" size="md" />
      </div>
    </div>

    <div class="flex min-w-0 flex-col">
      <p class="truncate text-sm font-semibold group-data-playing:text-blue-400">
        <MatchHighlighter :text="item.title" :query="searchQuery" />
      </p>
      <p class="truncate text-sm text-white/75">
        <MatchHighlighter :text="'artists' in item ? item.artists.join(', ') : 'Playlist'" :query="searchQuery" />
      </p>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from "vue";
import { Play } from "@boxicons/vue";

import type { Album, Playlist, Song } from "@/rpc.generated";
import { useAppStore } from "@/state/app";
import MatchHighlighter from "../MatchHighlighter";

import FallbackImage from "../FallbackImage.vue";
import { isSong } from "@/utils.ts";

const props = defineProps<{
  item: Playlist | Album | Song;
  searchQuery?: string;
}>();

const app = useAppStore();

const isPlaying = computed(() => {
  if (isSong(props.item)) return app.playerState?.song?.libraryID == props.item.libraryID;
  return app.playerState?.contextID == props.item.libraryID;
});
</script>
