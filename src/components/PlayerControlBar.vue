<template>
  <div class="flex flex-col items-center justify-center gap-2">
    <div class="flex items-center gap-5">
      <ControlBarAction :icon="faShuffle" :enabled="canShuffle" can-toggle />
      <ControlBarAction :icon="faBackwardStep" :enabled="canPrevious" @click="$emit('previous')" />

      <PlayPauseButton
        :class="{ 'opacity-50': !canPlay, 'pointer-events-none': !canPlay }"
        :playing="playing"
        @click="playing ? $emit('pause') : $emit('play')"
      />

      <ControlBarAction :icon="faForwardStep" :enabled="canNext" @click="$emit('next')" />
      <ControlBarAction :icon="faRepeat" :enabled="canRepeat" can-toggle v-model:on="isRepeat" />
    </div>

    <div class="flex items-center justify-center self-stretch">
      <TimeBar
        class="max-w-180 grow"
        :duration="currentDuration"
        :position="guessedPosition"
        @seek="(pos) => $emit('seek', pos)"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";

import PlayPauseButton from "../components/PlayPauseButton.vue";
import TimeBar from "../components/TimeBar.vue";

import { faBackwardStep } from "@fortawesome/free-solid-svg-icons/faBackwardStep";
import { faForwardStep } from "@fortawesome/free-solid-svg-icons/faForwardStep";
import { faShuffle } from "@fortawesome/free-solid-svg-icons/faShuffle";
import { faRepeat } from "@fortawesome/free-solid-svg-icons/faRepeat";
import ControlBarAction from "./ControlBarAction.vue";

defineEmits<{
  (ev: "play"): void;
  (ev: "pause"): void;
  (ev: "previous"): void;
  (ev: "next"): void;
  (ev: "seek", position: number): void;
}>();

const props = defineProps<{
  playing: boolean;
  stateUpdateTime: number;
  currentDuration?: number;
  currentPosition?: number;
  canPlay: boolean;
  canShuffle: boolean;
  canPrevious: boolean;
  canNext: boolean;
  canRepeat: boolean;
}>();

const isRepeat = defineModel<boolean>("isRepeat", { default: false });

const guessedPosition = ref<number>();

function updateGuessedPosition() {
  if (props.currentPosition != null) {
    guessedPosition.value =
      props.currentPosition + (props.playing ? (performance.now() - props.stateUpdateTime) / 1000 : 0);
  } else {
    guessedPosition.value = undefined;
  }

  requestAnimationFrame(updateGuessedPosition);
}
updateGuessedPosition();
</script>
