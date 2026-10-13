<template>
  <div class="grid size-full grid-rows-[70px_1fr_70px] gap-2 p-2 animate-appear-down">
    <div>
      <button @click="onLogOut">Log out</button>
    </div>

    <div class="grid grid-cols-[auto_1fr_auto] gap-2">
      <ResizablePanel
        side="left"
        :max-size="400"
        :min-size="40"
      ></ResizablePanel>
      <Panel side="center"></Panel>
      <ResizablePanel
        side="right"
        :max-size="400"
        :min-size="40"
      ></ResizablePanel>
    </div>

    <div class="grid grid-cols-[1fr_1fr_1fr]">
      <div></div>
      <div class="flex flex-col items-center justify-center gap-2">
        <div class="flex items-center gap-5">
          <FontAwesomeIcon :icon="faShuffle" class="text-[#b3b3b3]" />
          <FontAwesomeIcon :icon="faBackwardStep" class="text-[#b3b3b3]" />
          <PlayPauseButton />
          <FontAwesomeIcon :icon="faForwardStep" class="text-[#b3b3b3]" />
          <FontAwesomeIcon :icon="faRepeat" class="text-[#b3b3b3]" />
        </div>

        <TimeBar class="max-w-180.5 self-stretch" />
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
import { logOut } from "../generated/commands.ts";
import { useRouter } from "vue-router";

const router = useRouter();

async function onLogOut() {
  await logOut();

  router.push("/");
}
</script>
