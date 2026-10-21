<template>
  <div class="mb-2 px-2">
    <h1 class="mt-2 mb-5 font-bold text-white">Your Library</h1>

    <div class="mb-1 flex gap-2">
      <div
        class="cursor-pointer rounded-full bg-neutral-800 px-3 py-1 text-sm transition-colors duration-100 hover:bg-neutral-700 data-[active=true]:bg-white data-[active=true]:text-black"
        :data-active="currentTab == 'Albums'"
        @click="currentTab = 'Albums'"
      >
        Albums
      </div>
      <div
        class="cursor-pointer rounded-full bg-neutral-800 px-3 py-1 text-sm transition-colors duration-100 hover:bg-neutral-700 data-[active=true]:bg-white data-[active=true]:text-black"
        :data-active="currentTab == 'Playlists'"
        @click="currentTab = 'Playlists'"
      >
        Playlists
      </div>
    </div>
  </div>

  <SongContainerList :kind="tabToKind[currentTab]" />
</template>

<script setup lang="ts">
import { ref } from "vue";

import SongContainerList from "./SongContainerList.vue";
import { ItemKind } from "@/generated/types.ts";

type Tab = "Albums" | "Playlists";

const currentTab = ref<Tab>("Albums");

const tabToKind: Record<Tab, ItemKind> = {
  Albums: "Album",
  Playlists: "Playlist",
};
</script>
