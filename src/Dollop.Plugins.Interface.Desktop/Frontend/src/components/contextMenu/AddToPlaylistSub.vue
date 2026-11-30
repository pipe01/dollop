<template>
  <ContextMenuSub>
    <MenuSubTrigger :icon="Plus">Add to playlist</MenuSubTrigger>
    <ContextMenuPortal>
      <MenuSubContent class="w-70">
        <PlaylistPicker
          class="p-1"
          @picked="(p) => addSongsToPlaylist(p, songs)"
          @create-new="createPlaylistFromSongs(songs)"
        />
      </MenuSubContent>
    </ContextMenuPortal>
  </ContextMenuSub>
</template>

<script setup lang="ts">
import { ContextMenuPortal, ContextMenuSub } from "reka-ui";
import { Plus } from "@boxicons/vue";

import MenuSubTrigger from "./primitives/MenuSubTrigger.vue";
import MenuSubContent from "./primitives/MenuSubContent.vue";
import PlaylistPicker from "./PlaylistPicker.vue";
import { addSongsToPlaylist, createPlaylistFromSongs } from "./operations";
import type { Song } from "@/rpc.generated";

defineProps<{
  songs: Song[];
}>();
</script>
