<template>
  <div class="flex flex-col items-center justify-center gap-2">
    <div class="flex items-center gap-5">
      <ControlBarAction :enabled="!isEmpty" can-toggle>
        <Shuffle size="sm" />
      </ControlBarAction>
      <ControlBarAction :enabled="!isEmpty" @click="$emit('previous')">
        <SkipPrevious pack="filled" />
      </ControlBarAction>

      <PlayPauseButton
        :playing="!isEmpty && !isPaused"
        @click="isPaused ? $emit('play') : $emit('pause')"
        :disabled="!!isEmpty"
      />

      <ControlBarAction :enabled="!isEmpty" @click="$emit('next')">
        <SkipNext pack="filled" />
      </ControlBarAction>
      <ControlBarAction :enabled="!isEmpty" can-toggle :on="loopMode != LoopMode.None" @update:on="onLoopToggle">
        <Repeat size="sm" />
        <span
          v-if="loopMode == LoopMode.Song"
          class="absolute -top-0.5 left-1/2 -translate-x-1/2 bg-black text-xs font-bold"
          >1</span
        >
      </ControlBarAction>
    </div>

    <div class="flex items-center justify-center self-stretch">
      <TimeBar
        class="max-w-180 grow"
        :duration="currentDuration"
        :position="currentPosition"
        :can-seek="!isEmpty"
        @seek="(pos) => $emit('seek', pos)"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { Repeat, Shuffle, SkipNext, SkipPrevious } from "@boxicons/vue";

import PlayPauseButton from "../components/PlayPauseButton.vue";
import TimeBar from "../components/TimeBar.vue";

import ControlBarAction from "./ControlBarAction.vue";
import { LoopMode } from "@/rpc.generated.ts";

defineEmits<{
  (ev: "play"): void;
  (ev: "pause"): void;
  (ev: "previous"): void;
  (ev: "next"): void;
  (ev: "seek", position: number): void;
}>();

const props = defineProps<{
  isEmpty: boolean;
  isPaused: boolean;
  positionUpdateTime: number;
  currentDuration?: number;
  currentPosition?: number;
}>();

const loopMode = defineModel<LoopMode>("loopMode", { default: LoopMode.None });

const loopModeOrder = [LoopMode.None, LoopMode.All, LoopMode.Song];
function onLoopToggle() {
  loopMode.value = loopModeOrder[(loopModeOrder.indexOf(loopMode.value) + 1) % loopModeOrder.length];
}
</script>
