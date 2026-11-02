<template>
  <div class="flex flex-col items-center justify-center gap-2">
    <div class="flex items-center gap-5">
      <ControlBarAction :enabled="canShuffle" can-toggle>
        <Shuffle size="sm" />
      </ControlBarAction>
      <ControlBarAction :enabled="canPrevious" @click="$emit('previous')">
        <SkipPrevious pack="filled" />
      </ControlBarAction>

      <PlayPauseButton
        :playing="playing"
        @click="playing ? $emit('pause') : $emit('play')"
        :load-state="loadState"
        :disabled="!canPlay || loadState == 'Prefetching'"
      />

      <ControlBarAction :enabled="canNext" @click="$emit('next')">
        <SkipNext pack="filled" />
      </ControlBarAction>
      <ControlBarAction :enabled="canRepeat" can-toggle v-model:on="isRepeat">
        <Repeat size="sm" />
      </ControlBarAction>
    </div>

    <div class="flex items-center justify-center self-stretch">
      <TimeBar
        class="max-w-180 grow"
        :duration="currentDuration"
        :position="guessedPosition"
        :can-seek="canSeek"
        @seek="(pos) => $emit('seek', pos)"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";

import PlayPauseButton from "../components/PlayPauseButton.vue";
import TimeBar from "../components/TimeBar.vue";

import ControlBarAction from "./ControlBarAction.vue";
import type { LoadState } from "@/generated/types.ts";
import { Repeat, Shuffle, SkipNext, SkipPrevious } from "@boxicons/vue";

defineEmits<{
  (ev: "play"): void;
  (ev: "pause"): void;
  (ev: "previous"): void;
  (ev: "next"): void;
  (ev: "seek", position: number): void;
}>();

const props = defineProps<{
  playing: boolean;
  loadState: LoadState;
  stateUpdateTime: number;
  currentDuration?: number;
  currentPosition?: number;
  canPlay: boolean;
  canShuffle: boolean;
  canPrevious: boolean;
  canNext: boolean;
  canRepeat: boolean;
  canSeek: boolean;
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
