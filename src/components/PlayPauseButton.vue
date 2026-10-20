<template>
  <div
    class="relative flex size-8 cursor-pointer items-center justify-center rounded-full bg-white transition-transform duration-100 hover:scale-107 active:scale-100 active:brightness-75"
    :class="{ 'opacity-50': disabled, 'pointer-events-none': disabled }"
  >
    <FontAwesomeIcon
      :icon="isPrefetching ? faCircleNotch : !disabled && playing ? faPause : faPlay"
      :spin="isPrefetching"
      class="text-black"
    />

    <svg
      v-if="props.loadState == 'Prefetching' || props.loadState == 'Downloading'"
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

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";
import { faPause } from "@fortawesome/free-solid-svg-icons/faPause";
import { faCircleNotch } from "@fortawesome/free-solid-svg-icons/faCircleNotch";
import { LoadState } from "@/generated/types";

const props = defineProps<{
  disabled: boolean;
  playing: boolean;
  loadState: LoadState;
}>();

const radius = 90;
const circumference = 2 * radius * Math.PI;

const isPrefetching = computed(() => props.loadState == "Prefetching");
</script>
