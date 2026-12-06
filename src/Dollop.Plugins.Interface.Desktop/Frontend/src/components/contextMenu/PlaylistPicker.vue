<template>
  <div class="flex h-80 flex-col overflow-y-auto">
    <ContextMenuLabel class="bg-control relative h-8 text-white/65 hover:bg-white/20">
      <label class="absolute z-1 flex size-8 items-center justify-center rounded-full" for="contextMenuPlaylists">
        <Search size="sm" />
      </label>

      <div class="grid h-full grid-cols-[1fr_auto] rounded-md ps-8">
        <input
          class="h-full min-w-0 text-sm outline-none placeholder:text-white/60"
          v-model="searchQuery"
          id="contextMenuPlaylists"
          placeholder="Find a playlist"
        />

        <button v-if="searchQuery" class="me-2 cursor-pointer" @click="searchQuery = ''">
          <X size="sm" />
        </button>
      </div>
    </ContextMenuLabel>

    <ContextMenuItem
      class="mt-1 flex items-center truncate border-b border-white/10 p-2.5 ps-3 outline-none data-highlighted:bg-white/10"
      @select="$emit('createNew')"
    >
      <Plus class="me-2 inline text-white/70" size="xs" />
      New playlist
    </ContextMenuItem>

    <SongContainerList :kind="LibraryItemKind.Playlist" :estimate-size="40" :search-query="searchQuery">
      <template v-slot="{ item }">
        <ContextMenuItem
          v-if="item"
          class="truncate p-2.5 ps-3 outline-none data-highlighted:bg-white/10"
          @select="$emit('picked', item as Playlist)"
        >
          <MatchHighlighter :text="(item as Playlist).title" :query="searchQuery" />
        </ContextMenuItem>
        <ContextMenuLabel v-else class="m-3 h-3 w-1/2 animate-pulse rounded-sm bg-white/30" />
      </template>
    </SongContainerList>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { ContextMenuItem, ContextMenuLabel } from "reka-ui";
import { Plus, Search, X } from "@boxicons/vue";

import SongContainerList from "../SongContainerList.vue";
import MatchHighlighter from "../MatchHighlighter.ts";
import { LibraryItemKind, type Playlist } from "@/rpc.generated.ts";

defineEmits<{
  (ev: "picked", playlist: Playlist): void;
  (ev: "createNew"): void;
}>();

const searchQuery = ref<string>();
</script>
