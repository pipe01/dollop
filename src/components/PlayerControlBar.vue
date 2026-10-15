<template>
  <div class="flex flex-col items-center justify-center gap-2">
    <div class="flex items-center gap-5">
      <FontAwesomeIcon
        :icon="faShuffle"
        class="cursor-pointer transition-colors not-active:hover:text-gray-200 active:scale-95"
        :class="[canShuffle ? 'cursor-not-allowed text-gray-400' : 'pointer-events-none text-gray-400/50']"
      />
      <FontAwesomeIcon
        :icon="faBackwardStep"
        @click="$emit('previous')"
        class="cursor-pointer transition-colors not-active:hover:text-gray-200 active:scale-95"
        :class="[canPrevious ? 'cursor-not-allowed text-gray-400' : 'pointer-events-none text-gray-400/50']"
      />
      <PlayPauseButton
        :class="{ 'opacity-50': !canPlay, 'pointer-events-none': !canPlay }"
        :playing="playing"
        @click="playing ? $emit('pause') : $emit('play')"
      />
      <FontAwesomeIcon
        :icon="faForwardStep"
        @click="$emit('next')"
        class="cursor-pointer transition-colors not-active:hover:text-gray-200 active:scale-95"
        :class="[canNext ? 'cursor-not-allowed text-gray-400' : 'pointer-events-none text-gray-400/50']"
      />
      <FontAwesomeIcon
        :icon="faRepeat"
        class="cursor-pointer transition-colors not-active:hover:text-gray-200 active:scale-95"
        :class="[canRepeat ? 'cursor-not-allowed text-gray-400' : 'pointer-events-none text-gray-400/50']"
      />
    </div>

    <div class="flex items-center justify-center self-stretch">
      <TimeBar
        class="max-w-180 grow"
        :duration="currentDuration"
        :position="currentPosition"
        @seek="(pos) => $emit('seek', pos)"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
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
  (ev: "seek", positon: number): void;
}>();

defineProps<{
  playing: boolean;
  currentDuration?: number;
  currentPosition?: number;
  canPlay: boolean;
  canShuffle: boolean;
  canPrevious: boolean;
  canNext: boolean;
  canRepeat: boolean;
}>();
</script>
