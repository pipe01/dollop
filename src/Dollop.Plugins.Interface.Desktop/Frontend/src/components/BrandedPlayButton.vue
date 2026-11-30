<template>
  <button
    aria-label="Play"
    class="bg-brand-500 hover:not-active:bg-brand-400 active:bg-brand-600 cursor-pointer rounded-full p-2.5 shadow-lg/70 transition-[background-color,transform] duration-100 hover:not-active:scale-103"
  >
    <Play pack="filled" class="text-black" :size />
  </button>
</template>

<script setup lang="ts">
import { Play } from '@boxicons/vue';

defineProps<{
  size?: string;
}>();
</script>
