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
          <SmallSearchBox @input="(v) => (sidebarSearchQuery = v)" />
        </div>

        <div
          v-if="library.isLoaded"
          class="flex grow flex-col overflow-y-scroll"
        >
          <div
            v-if="filteredAlbums.length == 0 && sidebarSearchQuery.length > 0"
            class="my-auto self-center px-3 text-center"
          >
            <p class="mb-3 font-bold">
              Couldn't find &ldquo;{{ sidebarSearchQuery }}&rdquo;
            </p>
            <p class="text-sm">
              Try searching again using a different spelling or keyword.
            </p>
          </div>
          <router-link
            v-for="album in filteredAlbums"
            class="group grid cursor-pointer grid-cols-[auto_1fr] items-center gap-3 rounded-md p-2 hover:bg-white/7"
            :to="{ name: 'album', params: { id: album.id } }"
            :key="album.id"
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
      <PlayerControlBar
        v-if="playerState"
        :playing="playerState.playing"
        :current-duration="playerState.current_track?.duration"
        :current-position="playerState.position"
        @pause="onPause"
        @play="onPlay"
      />
      <div></div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";

import { useLibraryStore } from "../state/library.ts";

import Panel from "@/components/Panel.vue";
import ResizablePanel from "@/components/ResizablePanel.vue";
import HomeTopBar from "../components/HomeTopBar.vue";
import SmallSearchBox from "../components/SmallSearchBox.vue";
import PlayerControlBar from "@/components/PlayerControlBar.vue";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";

import { playerGetState, playerAction } from "@/generated/commands.ts";
import { State } from "@/generated/types.ts";
import { listen } from "@tauri-apps/api/event";
import { useIntervalFn } from "@vueuse/core";

const sidebarSearchQuery = ref("");

const library = useLibraryStore();
library.load();

const filteredAlbums = computed(() => {
  const query = sidebarSearchQuery.value.toLowerCase();

  return [...library.albums.values()].filter(
    (a) =>
      a.name.toLowerCase().includes(query) ||
      a.artist.toLowerCase().includes(query),
  );
});

const playerState = ref<State>();

listen("player-state", (s) => (playerState.value = s.payload as State));

async function refreshState() {
  playerState.value = await playerGetState();
}
refreshState();
useIntervalFn(refreshState, 250);

const onPause = () => playerAction("Pause");
const onPlay = () => playerAction("Play");
</script>
