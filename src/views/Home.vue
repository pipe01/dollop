<template>
  <div
    class="animate-appear-down grid size-full h-screen w-screen grid-rows-[70px_1fr_70px] gap-2 p-2"
  >
    <div>
      <HomeTopBar />
    </div>

    <div class="grid min-h-0 grid-cols-[auto_1fr_auto] gap-2">
      <ResizablePanel
        side="left"
        :max-size="400"
        :min-size="40"
        :starting-size="300"
        class="flex min-h-0 flex-col p-4"
      >
        <h1 class="font-bold text-white">Your Library</h1>

        <div v-if="library.isLoaded" class="overflow-y-auto">
          <div v-for="album in library.albums">
            <h1 class="truncate">{{ album.name }}</h1>
          </div>
        </div>
      </ResizablePanel>

      <Panel side="center" class="overflow-y-auto"> </Panel>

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
          <PlayPauseButton />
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
import Panel from "@/components/Panel.vue";
import ResizablePanel from "@/components/ResizablePanel.vue";
import PlayPauseButton from "../components/PlayPauseButton.vue";
import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faBackwardStep } from "@fortawesome/free-solid-svg-icons/faBackwardStep";
import { faForwardStep } from "@fortawesome/free-solid-svg-icons/faForwardStep";
import { faShuffle } from "@fortawesome/free-solid-svg-icons/faShuffle";
import { faRepeat } from "@fortawesome/free-solid-svg-icons/faRepeat";
import TimeBar from "../components/TimeBar.vue";
import HomeTopBar from "../components/HomeTopBar.vue";
import { useLibraryStore } from "../state/library.ts";
import PanelResizeHandle from "../components/PanelResizeHandle.vue";

const library = useLibraryStore();
library.load();
</script>
