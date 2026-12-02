<template>
  <div class="flex size-full flex-col ps-2 pt-2">
    <div class="mb-2 px-2">
      <h1 class="mt-2 mb-5 font-bold text-white">Your Library</h1>

      <div class="mb-1 flex gap-2">
        <button
          class="cursor-pointer rounded-full bg-neutral-800 px-3 py-1 text-sm transition-colors duration-100 hover:bg-neutral-700/70 data-[active=true]:bg-white data-[active=true]:text-black"
          :data-active="currentTab == 'Albums'"
          @click="currentTab = 'Albums'"
        >
          Albums
        </button>
        <button
          class="cursor-pointer rounded-full bg-neutral-800 px-3 py-1 text-sm transition-colors duration-100 hover:bg-neutral-700/70 data-[active=true]:bg-white data-[active=true]:text-black"
          :data-active="currentTab == 'Playlists'"
          @click="currentTab = 'Playlists'"
        >
          Playlists
        </button>
      </div>
    </div>

    <div class="mb-1 flex px-2">
      <SmallSearchBox @input="(v) => (searchQuery = v)" />
    </div>

    <SongContainerList
      :key="currentTab"
      :kind="tabToKind[currentTab]"
      :item-height="64"
      :search-query="searchQuery"
      data-testid="sidebar-albums"
    >
      <template v-slot="{ item, index, searchQuery, isLoading }">
        <ItemContextMenu v-if="item" :target="targetFor(item)">
          <router-link :to="{ name: currentTab == 'Albums' ? 'album' : 'playlist', params: { id: item.id } }">
            <MediumListItem :item="item" :search-query="searchQuery" />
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

import SongContainerList from "./SongContainerList.vue";
import SmallSearchBox from "@/components/SmallSearchBox.vue";

import { ItemKind } from "@/utils";

import ItemContextMenu from "./contextMenu/ItemContextMenu.vue";
import { targetFor } from "./contextMenu/entries";
import MediumListItem from "./items/MediumListItem.vue";

type Tab = "Albums" | "Playlists";

const currentTab = ref<Tab>("Albums");

const tabToKind: Record<Tab, ItemKind> = {
  Albums: ItemKind.Album,
  Playlists: ItemKind.Playlist,
};

const searchQuery = ref<string>();
</script>
