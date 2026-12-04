<template>
  <div
    class="group grid cursor-pointer grid-cols-[auto_1fr] items-center gap-3 rounded-md p-2 font-medium hover:bg-white/6 active:hover:bg-black"
    :data-playing="isPlaying ? true : undefined"
    active-class="bg-white/10 hover:bg-white/25! active:hover:bg-white/30!"
    data-testid="sidebar-album"
  >
    <div class="relative size-12 overflow-hidden" :class="[isArtist(item) ? 'rounded-full' : 'rounded-md']">
      <FallbackImage class="size-full object-cover" :width="48" :height="48" :src="item.primaryImage.thumbnail" />

      <div class="absolute inset-0 flex items-center justify-center bg-black/40 not-group-hover:invisible">
        <Play pack="filled" size="md" />
      </div>
    </div>

    <div class="flex min-w-0 flex-col">
      <p class="group-data-playing:text-brand-600 truncate text-sm font-semibold">
        <MatchHighlighter :text="isArtist(item) ? item.name : item.title" :query="searchQuery" />
      </p>
      <p class="truncate text-sm text-white/75">
        <template v-if="isArtist(item)">Artist</template>
        <span v-else>
          <template v-if="isAlbum(item)">Album • </template>
          <MatchHighlighter
            :text="'artists' in item ? item.artists.map((a) => a.name).join(', ') : 'Playlist'"
            :query="searchQuery"
          />
        </span>
      </p>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from "vue";
import { Play } from "@boxicons/vue";

import type { Album, Artist, Playlist, Song } from "@/rpc.generated";
import { useAppStore } from "@/state/app";
import MatchHighlighter from "../MatchHighlighter";

import FallbackImage from "../FallbackImage.vue";
import { isAlbum, isArtist, isSong } from "@/utils.ts";

const props = defineProps<{
  item: Playlist | Album | Song | Artist;
  searchQuery?: string;
}>();

const app = useAppStore();

const isPlaying = computed(() => {
  if (isSong(props.item)) return app.playerState?.song?.id == props.item.id;
  return app.playerState?.contextID == props.item.id;
});
</script>
