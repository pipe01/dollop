<template>
  <div class="flex size-full flex-col ps-2 pt-2">
    <div class="mb-2 px-2">
      <h1 class="mt-2 font-bold text-white mb-2">
        {{ mode == "library" ? "Your Library" : "Discovery" }}
      </h1>

      <!-- TODO: hide scrollbar and add buttons to scroll -->
      <div v-if="mode == 'library'" class="mt-3 mb-1 flex gap-2 overflow-x-auto">
        <button
          v-if="currentTab !== undefined"
          class="flex size-8 shrink-0 cursor-pointer items-center justify-center rounded-full bg-neutral-800 transition-colors duration-100 hover:bg-neutral-700/70 data-[active=true]:bg-white data-[active=true]:text-black"
          @click="currentTab = undefined"
        >
          <X :width="19" class="text-white/70" />
        </button>
        <template v-for="{ kind, name } in tabs">
          <button
            v-if="currentTab === undefined || currentTab == kind"
            class="cursor-pointer rounded-full bg-neutral-800 px-3 py-1.5 text-sm transition-colors duration-100 hover:bg-neutral-700/70 data-[active=true]:bg-white data-[active=true]:text-black"
            :data-active="currentTab == kind"
            @click="currentTab = kind"
          >
            {{ name }}
          </button>
        </template>
      </div>
    </div>

    <div v-if="mode == 'library'" class="mb-1 flex px-2">
      <SmallSearchBox @input="(v) => (searchQuery = v)" />
    </div>

    <SongContainerList
      :key="currentTab"
      :kind="currentTab"
      :estimate-size="64"
      :search-query="searchQuery"
      data-testid="sidebar-albums"
    >
      <template v-slot="{ item, index, searchQuery, isLoading }">
        <ItemContextMenu v-if="item" :target="targetFor(item)">
          <router-link :to="linkToItem(item)" active-class="bg-white/10 hover:bg-white/25! active:hover:bg-white/30! rounded-md">
            <CompactMediaItem :item="item" :search-query="searchQuery" />
          </router-link>
        </ItemContextMenu>

        <div v-else class="grid grid-cols-[auto_1fr] items-center gap-3 p-2" data-testid="sidebar-album-placeholder">
          <div class="size-12 rounded-md bg-white/30" :class="{ 'animate-pulse': isLoading }" />

          <div class="flex min-w-0 flex-col gap-2">
            <div
              class="h-3 truncate rounded-sm bg-white/30 text-sm"
              :class="{ 'animate-pulse': isLoading }"
              :style="{ width: 50 + (Math.sin(index) + 1) * 50 + 'px' }"
            ></div>
            <div
              class="h-3 truncate rounded-sm bg-white/30 text-sm"
              :class="{ 'animate-pulse': isLoading }"
              :style="{ width: 30 + (Math.cos(index * 3) + 1) * 30 + 'px' }"
            ></div>
          </div>
        </div>
      </template>
    </SongContainerList>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { X } from "@boxicons/vue";

import SongContainerList from "./SongContainerList.vue";
import SmallSearchBox from "@/components/SmallSearchBox.vue";

import { linkToItem, useCurrentMode } from "@/utils";

import ItemContextMenu from "./contextMenu/ItemContextMenu.vue";
import { targetFor } from "./contextMenu/entries";
import CompactMediaItem from "./items/CompactMediaItem.vue";
import { LibraryItemKind } from "@/rpc.generated.ts";

const mode = useCurrentMode();

const tabs = [
  { kind: LibraryItemKind.Playlist, name: "Playlist" },
  { kind: LibraryItemKind.Artist, name: "Artists" },
  { kind: LibraryItemKind.Album, name: "Albums" },
];

const currentTab = ref<LibraryItemKind>();

const searchQuery = ref<string>();
</script>
