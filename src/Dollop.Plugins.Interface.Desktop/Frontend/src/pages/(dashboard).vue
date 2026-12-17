<template>
  <div class="animate-appear-down grid size-full h-screen w-screen grid-rows-[64px_1fr_88px] px-2">
    <div>
      <DashboardTopBar />
    </div>

    <div class="flex min-h-0 min-w-0 gap-2">
      <ResizablePanel
        v-if="showLeftPanel"
        side="left"
        :max-size="400"
        :min-size="170"
        :starting-size="300"
        class="flex min-h-0 shrink-0 flex-col"
      >
        <LibrarySidebar v-if="mode == 'library'" />
        <DiscoverySidebar v-else-if="mode == 'find'" />
      </ResizablePanel>

      <div class="bg-surface relative grow overflow-hidden rounded-lg" ref="centerPanel">
        <router-view v-slot="{ Component, route }">
          <Suspense>
            <component :is="Component" :key="route.path"></component>
          </Suspense>
        </router-view>
      </div>

      <ResizablePanel
        v-if="showRightPanel"
        side="right"
        :max-size="330"
        :min-size="230"
        :starting-size="280"
        class="shrink-0"
      >
        <Queue v-if="showQueue" @close="showQueue = false" />
        <NowPlaying v-else />
      </ResizablePanel>
    </div>

    <div class="grid grid-cols-3 items-center">
      <div>
        <div class="grid grid-cols-[auto_1fr] items-center ps-2" v-if="app.playerState?.song">
          <ItemContextMenu :target="{ kind: 'songs', songs: [app.playerState.song] }">
            <FallbackImage
              class="size-14 cursor-pointer rounded-md object-cover"
              :src="app.playerState.song.primaryImage.thumbnail"
              :width="56"
              :height="56"
              @click="showNowPlaying = true"
            />
          </ItemContextMenu>

          <div class="ms-3 flex min-w-0 flex-col font-medium">
            <p class="truncate text-sm">
              <ItemContextMenu :target="{ kind: 'songs', songs: [app.playerState.song] }">
                <router-link
                  class="hover:underline"
                  :to="{ name: 'album', params: { id: app.playerState.song.albumID } }"
                >
                  {{ app.playerState.song.title }}
                </router-link>
              </ItemContextMenu>
            </p>
            <p class="truncate text-sm opacity-60">
              <ArtistNameList :artists="app.playerState.song.artists" />
            </p>
          </div>
        </div>
      </div>

      <PlayerControlBar
        :is-empty="!app.playerState?.song"
        :is-paused="app.playerState?.isPaused ?? true"
        :current-duration="app.playerState?.song?.duration"
        :current-position="app.playerPosition.time"
        @pause="PlayerController.setPaused(true)"
        @play="PlayerController.setPaused(false)"
        @next="PlayerController.skipForwards()"
        @previous="PlayerController.skipBackwards()"
        @seek="onSeek"
        :loop-mode="app.playerState?.loopMode"
        @update:loop-mode="setLooping"
      />

      <div class="flex items-center justify-end pe-2">
        <TextTooltip as-child text="Show lyrics">
          <router-link
            to="/lyrics"
            class="me-2 cursor-pointer text-gray-400 transition-colors hover:not-active:text-white"
          >
            <MicrophoneAlt2 size="sm" />
          </router-link>
        </TextTooltip>
        <TextTooltip as-child text="Show queue">
          <button
            class="me-2 cursor-pointer text-gray-400 transition-colors hover:not-active:text-white"
            @click="showQueue = !showQueue"
          >
            <QueueIcon size="sm" />
          </button>
        </TextTooltip>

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
import { computed, ref, useTemplateRef } from "vue";
import { useEventListener, useWindowFocus } from "@vueuse/core";
import { MicrophoneAlt2, Queue as QueueIcon, VolumeFull } from "@boxicons/vue";
import { filter } from "rxjs";
import { useSubscription } from "@vueuse/rxjs";
import { useRouter } from "vue-router";

import ResizablePanel from "@/components/ResizablePanel.vue";
import DashboardTopBar from "@/components/DashboardTopBar.vue";
import PlayerControlBar from "@/components/PlayerControlBar.vue";
import Slider from "@/components/Slider.vue";
import LibrarySidebar from "@/components/LibrarySidebar.vue";

import { useAppStore } from "@/state/app.ts";
import { reloadLibrary, resetScrollOnNavigate, useCurrentMode } from "@/utils";
import { LibraryController, LoopMode, PlayerController } from "@/rpc.generated";
import Queue from "../components/sidebar/Queue.vue";
import NowPlaying from "../components/sidebar/NowPlaying.vue";
import FallbackImage from "@/components/FallbackImage.vue";
import ArtistNameList from "@/components/ArtistNameList.vue";
import ItemContextMenu from "@/components/contextMenu/ItemContextMenu.vue";
import DiscoverySidebar from "@/components/DiscoverySidebar.vue";
import { throttle } from "lodash";
import TextTooltip from "@/components/TextTooltip.vue";

const app = useAppStore();
const router = useRouter();

const centerPanel = useTemplateRef("centerPanel");
resetScrollOnNavigate(centerPanel);

const showNowPlaying = ref(false);
const showQueue = ref(false);

const showLeftPanel = computed(() => !router.currentRoute.value.meta.hideLeftDashboardPanel);
const showRightPanel = computed(() => showNowPlaying.value || showQueue.value);
const mode = useCurrentMode();

const focused = useWindowFocus();

LibraryController.reload();

const throttledReload = throttle(reloadLibrary, 2000, { trailing: false });

useEventListener(window, "keydown", (e) => {
  if (e.key == "F5") {
    e.preventDefault();
    if (e.ctrlKey) location.reload();
    else throttledReload();
  }
});

useSubscription(PlayerController.getState().subscribe((s) => (app.playerState = s)));
useSubscription(
  PlayerController.getPosition()
    .pipe(filter((p) => focused.value || Math.floor(p) !== Math.floor(app.playerPosition.time)))
    .subscribe((p) => {
      app.playerPosition = {
        time: p,
        updatedAt: performance.now(),
      };
    }),
);

async function onSeek(pos: number) {
  app.playerPosition = {
    time: pos,
    updatedAt: performance.now(),
  };
  await PlayerController.seek(pos);
}

async function setVolume(volume: number) {
  await PlayerController.setVolume(volume);
}

async function setLooping(loopMode: LoopMode) {
  await PlayerController.setLoopMode(loopMode);
}
</script>
