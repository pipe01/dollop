<template>
  <div class="animate-appear-down grid size-full h-screen w-screen grid-rows-[64px_1fr_88px] px-2">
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

        <div class="flex grow flex-col overflow-y-scroll">
          <!-- Albums list -->
          <template v-if="loadedAlbums">
            <div
              v-if="filteredAlbums.length == 0 && sidebarSearchQuery.length > 0"
              class="my-auto self-center px-3 text-center"
            >
              <p class="mb-3 font-bold">Couldn't find &ldquo;{{ sidebarSearchQuery }}&rdquo;</p>
              <p class="text-sm">Try searching again using a different spelling or keyword.</p>
            </div>
            <router-link
              v-for="album in filteredAlbums"
              class="group grid cursor-pointer grid-cols-[auto_1fr] items-center gap-3 rounded-md p-2 hover:bg-white/7"
              :to="{ name: 'album', params: { id: album.id } }"
              :key="album.id"
            >
              <div class="relative size-12 overflow-hidden rounded-md">
                <img class="size-full object-cover" :src="app.getAlbumArtUrl(album)" />

                <div class="absolute inset-0 flex items-center justify-center bg-black/40 not-group-hover:invisible">
                  <FontAwesomeIcon :icon="faPlay" size="lg" />
                </div>
              </div>

              <div class="flex min-w-0 flex-col">
                <p class="truncate text-sm">{{ album.title }}</p>
                <p class="truncate text-sm text-white/75">
                  {{ album.artists.join(", ") }}
                </p>
              </div>
            </router-link>
          </template>

          <!-- Album placeholders -->
          <template v-else>
            <div v-for="i in 50" class="grid grid-cols-[auto_1fr] items-center gap-3 p-2">
              <div class="size-12 animate-pulse rounded-md bg-white/30"></div>

              <div class="flex min-w-0 flex-col gap-2">
                <div
                  class="h-3 animate-pulse truncate rounded-sm bg-white/30 text-sm"
                  :style="{ width: 50 + (Math.sin(i) + 1) * 50 + 'px' }"
                ></div>
                <div
                  class="h-3 animate-pulse truncate rounded-sm bg-white/30 text-sm"
                  :style="{ width: 30 + (Math.cos(i * 3) + 1) * 30 + 'px' }"
                ></div>
              </div>
            </div>
          </template>
        </div>
      </ResizablePanel>

      <Panel side="center" class="overflow-y-auto">
        <router-view v-slot="{ Component }">
          <Suspense>
            <component :is="Component"></component>
          </Suspense>
        </router-view>
      </Panel>

      <ResizablePanel side="right" :max-size="400" :min-size="40"></ResizablePanel>
    </div>

    <div class="grid grid-cols-3 items-center">
      <div>
        <div class="grid grid-cols-[auto_1fr] items-center ps-2" v-if="currentPlayingAlbum">
          <img class="size-14 rounded-md object-cover" :src="app.getAlbumArtUrl(currentPlayingAlbum)" />

          <div class="ms-3 flex min-w-0 flex-col">
            <p class="truncate text-sm">
              <router-link class="hover:underline" :to="{ name: 'album', params: { id: currentPlayingAlbum.id } }">
                {{ playerState!.current_track!.title }}
              </router-link>
            </p>
            <p class="truncate text-sm opacity-60">
              {{ currentPlayingAlbum.artists.join(", ") }}
            </p>
          </div>
        </div>
      </div>

      <PlayerControlBar
        v-if="playerState"
        :playing="playerState.playing"
        :state-update-time="playerState.updatedAt"
        :current-duration="playerState.current_track?.duration"
        :current-position="playerState.position"
        @pause="playerAction('Pause')"
        @play="playerAction('Play')"
        @next="playerAction('Next')"
        @previous="playerAction('Previous')"
        @seek="onSeek"
        :can-play="!!playerState.current_track"
        :can-shuffle="!!playerState.current_track"
        :can-previous="!!playerState.current_track"
        :can-next="!!playerState.current_track"
        :can-repeat="!!playerState.current_track"
      />

      <div class="flex justify-end pe-2">
        <Slider :model-value="playerState?.volume ?? 0" @update:model-value="setVolume" class="w-25" />
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { computedAsync, useAsyncState, useEventListener, useIntervalFn } from "@vueuse/core";
import { listen } from "@tauri-apps/api/event";

import Panel from "@/components/Panel.vue";
import ResizablePanel from "@/components/ResizablePanel.vue";
import HomeTopBar from "@/components/HomeTopBar.vue";
import SmallSearchBox from "@/components/SmallSearchBox.vue";
import PlayerControlBar from "@/components/PlayerControlBar.vue";
import Slider from "@/components/Slider.vue";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";

import {
  playerGetState,
  playerAction,
  libraryGetAlbums,
  libraryGetAlbum,
  libraryClearCache,
} from "@/generated/commands.ts";
import { State } from "@/generated/types.ts";
import { useAppStore } from "@/state/app.ts";

const sidebarSearchQuery = ref("");

const app = useAppStore();

const {
  state: albums,
  executeImmediate: reloadAlbums,
  isReady: loadedAlbums,
} = useAsyncState(() => libraryGetAlbums(), []);

useEventListener(window, "keydown", async (e) => {
  if (e.key == "F5") {
    await libraryClearCache();
    await reloadAlbums();
  }
});

const filteredAlbums = computed(() => {
  const query = sidebarSearchQuery.value.toLowerCase();

  return albums.value.filter(
    (a) => a.title.toLowerCase().includes(query) || a.artists.some((r) => r.toLowerCase().includes(query)),
  );
});

const playerState = ref<State & { updatedAt: number }>();
listen("player-state", (s) => (playerState.value = { ...(s.payload as State), updatedAt: performance.now() }));
async function refreshState() {
  const state = await playerGetState();
  playerState.value = { ...state, updatedAt: performance.now() };
}
refreshState();
useIntervalFn(refreshState, 2000);

const currentPlayingAlbum = computedAsync(async () => {
  if (playerState.value?.current_track) return await libraryGetAlbum(playerState.value.current_track.album_id);
  return null;
});

const onSeek = (pos: number) => playerAction({ SetPosition: pos });

async function setVolume(volume: number) {
  await playerAction({ SetVolume: volume });
}
</script>
