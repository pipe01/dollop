<template>
  <CompactListItem
    v-if="item"
    :image="item.primaryImage.thumbnail"
    playable
    :rounded="isArtist(item)"
    :highlight="isPlaying"
  >
    <template #name>
      <MatchHighlighter :text="isArtist(item) ? item.name : item.title" :query="searchQuery" />
    </template>
    <template #subtitle>
      <template v-if="isArtist(item)">Artist</template>
      <span v-else>
        <template v-if="isAlbum(item)">Album • </template>
        <MatchHighlighter
          :text="'artists' in item ? item.artists.map((a) => a.name).join(', ') : 'Playlist'"
          :query="searchQuery"
        />
      </span>
    </template>
  </CompactListItem>
</template>

<script setup lang="ts">
import { computed } from "vue";

import type { Album, Artist, Playlist, Song } from "@/rpc.generated";
import { useAppStore } from "@/state/app";
import MatchHighlighter from "../MatchHighlighter.ts";

import { isAlbum, isArtist, isSong } from "@/utils.ts";
import CompactListItem from "./CompactListItem.vue";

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
