<template>
  <div
    class="animate-appear-down grid size-full h-screen w-screen grid-rows-[64px_1fr_72px] p-2"
  >
    <div>
      <HomeTopBar />
    </div>

    <div class="grid min-h-0 grid-cols-[auto_1fr_auto] gap-2">
      <ResizablePanel
        side="left"
        :max-size="400"
        :min-size="170"
        :starting-size="300"
        class="flex min-h-0 flex-col p-2"
      >
        <h1 class="ms-2 mt-2 mb-5 font-bold text-white">Your Library</h1>

        <div class="mb-2 flex px-2">
          <SmallSearchBox @input="v => sidebarSearchQuery = v" />
        </div>

        <div v-if="library.isLoaded" class="flex flex-col grow overflow-y-scroll">
          <div v-if="filteredAlbums.length == 0 && sidebarSearchQuery.length > 0" class="self-center my-auto text-center px-3">
            <p class="font-bold mb-3">Couldn't find &ldquo;{{ sidebarSearchQuery }}&rdquo;</p>
            <p class="text-sm">Try searching again using a different spelling or keyword.</p>
          </div>
          <router-link
            v-for="album in filteredAlbums"
            class="group grid cursor-pointer grid-cols-[auto_1fr] items-center gap-3 rounded-md p-2 hover:bg-white/7"
            :to="{ name: 'album', params: { id: album.jellyfinId } }"
            :key="album.jellyfinId"
          >
            <div class="relative size-12 overflow-hidden rounded-md">
              <img class="size-full object-cover" :src="album.artUrl" />

              <div
                class="absolute inset-0 flex items-center justify-center bg-black/40 not-group-hover:invisible"
              >
                <FontAwesomeIcon :icon="faPlay" size="lg" />
              </div>
            </div>

            <div class="flex min-w-0 flex-col">
              <p class="truncate text-sm">{{ album.name }}</p>
              <p class="truncate text-sm opacity-60">{{ album.artist }}</p>
            </div>
          </router-link>
        </div>
      </ResizablePanel>

      <Panel side="center" class="overflow-y-auto">
        <router-view />
      </Panel>

      <ResizablePanel
        side="right"
        :max-size="400"
        :min-size="40"
      ></ResizablePanel>
    </div>

    <div class="grid grid-cols-3">
      <div></div>
      <div class="flex flex-col items-center justify-center gap-2">
        <div class="flex items-center gap-5">
          <FontAwesomeIcon :icon="faShuffle" class="text-gray-400" />
          <FontAwesomeIcon :icon="faBackwardStep" class="text-gray-400" />
          <PlayPauseButton @click="onPlayPauseClick" />
          <FontAwesomeIcon :icon="faForwardStep" class="text-gray-400" />
          <FontAwesomeIcon :icon="faRepeat" class="text-gray-400" />
        </div>

        <TimeBar class="max-w-180 self-stretch" />
      </div>
      <div></div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";

import { useLibraryStore } from "../state/library.ts";

import Panel from "@/components/Panel.vue";
import ResizablePanel from "@/components/ResizablePanel.vue";
import PlayPauseButton from "../components/PlayPauseButton.vue";
import TimeBar from "../components/TimeBar.vue";
import HomeTopBar from "../components/HomeTopBar.vue";
import SmallSearchBox from "../components/SmallSearchBox.vue";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";
import { faBackwardStep } from "@fortawesome/free-solid-svg-icons/faBackwardStep";
import { faForwardStep } from "@fortawesome/free-solid-svg-icons/faForwardStep";
import { faShuffle } from "@fortawesome/free-solid-svg-icons/faShuffle";
import { faRepeat } from "@fortawesome/free-solid-svg-icons/faRepeat";
import { playerGetState, playerPause, playerPlay } from "@/generated/commands.ts";

const sidebarSearchQuery = ref("");

const library = useLibraryStore();
library.load();

const filteredAlbums = computed(() => {
  const query = sidebarSearchQuery.value.toLowerCase();

  return [...library.albums.values()].filter(a => a.name.toLowerCase().includes(query) || a.artist.toLowerCase().includes(query));
});

async function onPlayPauseClick() {
  const playerState = await playerGetState();

  if (playerState.playing) {
    await playerPause();
  } else {
    await playerPlay();
  }
}
</script>
