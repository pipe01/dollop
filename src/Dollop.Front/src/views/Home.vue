<template>
  <div class="animate-appear-down grid size-full h-screen w-screen grid-rows-[64px_1fr_88px] px-2">
    <div>
      <HomeTopBar />
    </div>

    <div class="flex min-h-0 gap-2">
      <ResizablePanel
        side="left"
        :max-size="400"
        :min-size="170"
        :starting-size="300"
        class="flex min-h-0 shrink-0 flex-col p-2 contain-layout contain-size"
      >
        <HomeSidebar />
      </ResizablePanel>

      <Panel side="center" class="grow overflow-y-auto">
        <router-view v-slot="{ Component, route }">
          <Suspense>
            <component :is="Component" :key="route.path"></component>
          </Suspense>
        </router-view>
      </Panel>

      <ResizablePanel
        v-if="showRightPanel"
        side="right"
        :max-size="400"
        :min-size="40"
        class="contain-layout contain-size"
      ></ResizablePanel>
    </div>

    <div class="grid grid-cols-3 items-center">
      <div>
        <div
          class="grid grid-cols-[auto_1fr] items-center ps-2"
          v-if="currentPlayingAlbum && app.playerState?.current_track"
        >
          <img class="size-14 rounded-md object-cover" :src="app.getItemArtUrl(app.playerState.current_track, 56)" />

          <div class="ms-3 flex min-w-0 flex-col font-medium">
            <p class="truncate text-sm">
              <router-link
                class="hover:underline"
                :to="{ name: 'album', params: { id: app.playerState.current_track.album_id[1] } }"
              >
                {{ app.playerState.current_track.title }}
              </router-link>
            </p>
            <p class="truncate text-sm opacity-60">
              {{ app.playerState.current_track.artists.join(", ") }}
            </p>
          </div>
        </div>
      </div>

      <PlayerControlBar
        v-if="app.playerState"
        :playing="app.playerState.playing"
        :current-duration="app.playerState.current_track?.duration"
        :current-position="playbackPosition.position"
        :state-update-time="playbackPosition.updatedAt"
        :load-state="app.playerState.load_state"
        @pause="'TODO:'"
        @play="'TODO:'"
        @next="'TODO:'"
        @previous="'TODO:'"
        @seek="onSeek"
        :can-play="!!app.playerState.current_track"
        :can-shuffle="!!app.playerState.current_track"
        :can-previous="!!app.playerState.current_track"
        :can-next="!!app.playerState.current_track"
        :can-repeat="!!app.playerState.current_track"
        :can-seek="app.playerState.load_state == 'Loaded'"
        :is-repeat="app.playerState.is_looping"
        v-on:update:is-repeat="setLooping"
      />

      <div class="flex items-center justify-end pe-2">
        <VolumeFull class="me-2 text-gray-400" size="sm" pack="filled" />
        <Slider
          :model-value="app.playerState?.volume ?? 0"
          type="percentage"
          @update:model-value="setVolume"
          class="w-25"
          allow-scroll
        />
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { computedAsync, useEventListener } from "@vueuse/core";
import { VolumeFull } from "@boxicons/vue";

import Panel from "@/components/Panel.vue";
import ResizablePanel from "@/components/ResizablePanel.vue";
import HomeTopBar from "@/components/HomeTopBar.vue";
import PlayerControlBar from "@/components/PlayerControlBar.vue";
import Slider from "@/components/Slider.vue";
import HomeSidebar from "@/components/HomeSidebar.vue";

import { useAppStore } from "@/state/app.ts";
import { emitter } from "@/events";
import { listen } from "@/listen";
import { reloadLibrary } from "@/utils";
import { LibraryController } from "@/rpc.generated";
import { throttle } from "lodash";

const app = useAppStore();

const showRightPanel = ref(false);

LibraryController.reload();
LibraryController.events.on("Loaded", isFirst => {
  if (!isFirst)
    emitter.emit("toast", { message: "Reloaded library", severity: "info", duration: 1500 });
});

const throttledReload = throttle(reloadLibrary, 2500);
useEventListener(window, "keydown", async (e) => {
  if (e.key == "F5") {
    if (e.ctrlKey) location.reload();
    else throttledReload();
  }
});

const playbackPosition = ref<{ position: number; updatedAt: number }>({ position: 0, updatedAt: performance.now() });

listen("PlayerStateUpdate", (s) => (app.playerState = s));
// async function refreshState() {
//   const state = await playerGetState();
//   app.playerState = state;
// }
// refreshState();

listen("PlayerPositionUpdate", (e) => (playbackPosition.value = { position: e, updatedAt: performance.now() }));

const currentPlayingAlbum = computedAsync(async () => {
  if (app.playerState?.current_track) return await LibraryController.lookupAlbum(app.playerState.current_track.album_id);
  return null;
});

async function onSeek(pos: number) {
  playbackPosition.value = { position: pos, updatedAt: performance.now() };
  // await playerAction({ SetPosition: pos });
}

async function setVolume(volume: number) {
  app.playerState!.volume = volume;
  // await playerAction({ SetVolume: volume });
}

async function setLooping(loop: boolean) {
  // await playerAction({ SetLoop: loop });
}
</script>
