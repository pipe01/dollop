<template>
  <div
    class="relative flex size-8 cursor-pointer items-center justify-center rounded-full bg-white transition-transform duration-100 hover:scale-107 active:scale-100 active:brightness-75"
    :class="{ 'opacity-50': disabled, 'pointer-events-none': disabled }"
  >
    <component :is="playing ? Pause : Play" fill="black" pack="filled" size="base" />
  </div>
</template>

<script setup lang="ts">
import { Pause, Play } from "@boxicons/vue";

const props = defineProps<{
  disabled: boolean;
  playing: boolean;
}>();
</script>
