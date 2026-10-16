<template>
  <div class="flex flex-col items-center justify-center gap-2">
    <div class="flex items-center gap-5">
      <FontAwesomeIcon
        :icon="faShuffle"
        class="transition-colors"
        :class="[
          canShuffle
            ? 'cursor-pointer text-gray-400 not-active:hover:text-gray-200 active:scale-95'
            : 'cursor-not-allowed text-gray-400/50',
        ]"
      />
      <FontAwesomeIcon
        :icon="faBackwardStep"
        @click="$emit('previous')"
        class="transition-colors"
        :class="[
          canPrevious
            ? 'cursor-pointer text-gray-400 not-active:hover:text-gray-200 active:scale-95'
            : 'cursor-not-allowed text-gray-400/50',
        ]"
      />
      <PlayPauseButton
        :class="{ 'opacity-50': !canPlay, 'pointer-events-none': !canPlay }"
        :playing="playing"
        @click="playing ? $emit('pause') : $emit('play')"
      />
      <FontAwesomeIcon
        :icon="faForwardStep"
        @click="$emit('next')"
        class="transition-colors"
        :class="[
          canNext
            ? 'cursor-pointer text-gray-400 not-active:hover:text-gray-200 active:scale-95'
            : 'cursor-not-allowed text-gray-400/50',
        ]"
      />
      <FontAwesomeIcon
        :icon="faRepeat"
        class="transition-colors"
        :class="[
          canRepeat
            ? 'cursor-pointer text-gray-400 not-active:hover:text-gray-200 active:scale-95'
            : 'cursor-not-allowed text-gray-400/50',
        ]"
      />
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

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faBackwardStep } from "@fortawesome/free-solid-svg-icons/faBackwardStep";
import { faForwardStep } from "@fortawesome/free-solid-svg-icons/faForwardStep";
import { faShuffle } from "@fortawesome/free-solid-svg-icons/faShuffle";
import { faRepeat } from "@fortawesome/free-solid-svg-icons/faRepeat";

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
