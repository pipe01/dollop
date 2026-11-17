<template>
  <div class="flex flex-col items-center justify-center gap-2">
    <div class="flex items-center gap-5">
      <ControlBarAction :enabled="canPlay" can-toggle>
        <Shuffle size="sm" />
      </ControlBarAction>
      <ControlBarAction :enabled="canPlay" @click="$emit('previous')">
        <SkipPrevious pack="filled" />
      </ControlBarAction>

      <PlayPauseButton
        :playing="isPlaying"
        @click="isPlaying ? $emit('pause') : $emit('play')"
        :playback-status="status"
        :disabled="!canPlay || status == PlaybackStatus.Preloading"
      />

      <ControlBarAction :enabled="canPlay" @click="$emit('next')">
        <SkipNext pack="filled" />
      </ControlBarAction>
      <ControlBarAction :enabled="canPlay" can-toggle :on="loopMode != LoopMode.None" @update:on="onLoopToggle">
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
        :position="guessedPosition"
        :can-seek="status == PlaybackStatus.Playing || status == PlaybackStatus.Paused"
        @seek="(pos) => $emit('seek', pos)"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { Repeat, Shuffle, SkipNext, SkipPrevious } from "@boxicons/vue";

import PlayPauseButton from "../components/PlayPauseButton.vue";
import TimeBar from "../components/TimeBar.vue";

import ControlBarAction from "./ControlBarAction.vue";
import { LoopMode, PlaybackStatus } from "@/rpc.generated.ts";

defineEmits<{
  (ev: "play"): void;
  (ev: "pause"): void;
  (ev: "previous"): void;
  (ev: "next"): void;
  (ev: "seek", position: number): void;
}>();

const props = defineProps<{
  status: PlaybackStatus;
  positionUpdateTime: number;
  currentDuration?: number;
  currentPosition?: number;
}>();

const canPlay = computed(() => props.status != PlaybackStatus.Empty && props.status != PlaybackStatus.Preloading);
const isPlaying = computed(() => props.status == PlaybackStatus.Playing);

const loopMode = defineModel<LoopMode>("loopMode", { default: LoopMode.None });

const guessedPosition = ref<number>();

let frameRequest: ReturnType<typeof requestAnimationFrame> | null = null;
function updateGuessedPosition() {
  if (props.currentPosition != null) {
    guessedPosition.value =
      props.currentPosition + (isPlaying.value ? (performance.now() - props.positionUpdateTime) / 1000 : 0);
  } else {
    guessedPosition.value = undefined;
  }

  frameRequest = requestAnimationFrame(updateGuessedPosition);
}
watch(
  isPlaying,
  (isPlaying) => {
    if (isPlaying && frameRequest === null) {
      updateGuessedPosition();
    } else if (!isPlaying && frameRequest !== null) {
      cancelAnimationFrame(frameRequest);
      frameRequest = null;
    }
  },
  { immediate: true },
);

const loopModeOrder = [LoopMode.None, LoopMode.All, LoopMode.Song];
function onLoopToggle() {
  loopMode.value = loopModeOrder[(loopModeOrder.indexOf(loopMode.value) + 1) % loopModeOrder.length];
}
</script>
