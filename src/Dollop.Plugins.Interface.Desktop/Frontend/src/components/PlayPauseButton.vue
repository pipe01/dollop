<template>
  <div
    class="relative flex size-8 cursor-pointer items-center justify-center rounded-full bg-white transition-transform duration-100 hover:scale-107 active:scale-100 active:brightness-75"
    :class="{ 'opacity-50': disabled, 'pointer-events-none': disabled }"
  >
    <component
      :is="isPrefetching ? LoaderDots : !disabled && playing ? Pause : Play"
      fill="black"
      pack="filled"
      :size="isPrefetching ? 'sm' : 'base'"
      :class="{ 'animate-spin': isPrefetching }"
    />

    <svg
      v-if="props.playbackStatus == PlaybackStatus.Preloading"
      viewBox="-25 -25 250 250"
      version="1.1"
      xmlns="http://www.w3.org/2000/svg"
      class="pointer-events-none absolute size-15/10 rounded-full"
    >
      <circle
        class="animate-ring"
        :r="radius"
        cx="100"
        cy="100"
        stroke="oklch(62.3% 0.214 259.815)"
        stroke-width="20px"
        fill="transparent"
        :stroke-dasharray="circumference / 4"
        :style="{ '--ring-circumference': circumference }"
      ></circle>
    </svg>
  </div>
</template>

<script setup lang="ts">
import { computed } from "vue";
import { LoaderDots, Pause, Play } from "@boxicons/vue";
import { PlaybackStatus } from "@/rpc.generated";

const props = defineProps<{
  disabled: boolean;
  playing: boolean;
  playbackStatus: PlaybackStatus;
}>();

const radius = 90;
const circumference = 2 * radius * Math.PI;

const isPrefetching = computed(() => props.playbackStatus == PlaybackStatus.Preloading);
</script>
