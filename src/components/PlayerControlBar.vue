<template>
  <div class="flex flex-col items-center justify-center gap-2">
    <div class="flex items-center gap-5">
      <FontAwesomeIcon :icon="faShuffle" class="text-gray-400" />
      <FontAwesomeIcon :icon="faBackwardStep" class="text-gray-400" />
      <PlayPauseButton
        :playing="playing"
        @click="playing ? $emit('pause') : $emit('play')"
      />
      <FontAwesomeIcon :icon="faForwardStep" class="text-gray-400" />
      <FontAwesomeIcon :icon="faRepeat" class="text-gray-400" />
    </div>

    <div class="self-stretch flex items-center justify-center">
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
  (ev: "seek", positon: number): void;
}>();

defineProps<{
  playing: boolean;
  currentDuration?: number;
  currentPosition?: number;
}>();
</script>
