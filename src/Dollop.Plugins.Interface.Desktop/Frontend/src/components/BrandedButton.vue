<template>
  <button
    class="bg-brand-500 hover:not-active:bg-brand-400 active:bg-brand-600 cursor-pointer rounded-full shadow-lg/70 transition-[background-color,transform] duration-100 hover:not-active:scale-103"
    :class="[big ? 'p-3' : 'p-2.5']"
  >
    <component :is="icon" pack="filled" class="text-black" :size="big ? 'md' : undefined" />
  </button>
</template>

<script setup lang="ts">
import { Play } from "@boxicons/vue";
import type { Component } from "vue";

const { icon = Play } = defineProps<{
  big?: boolean;
  icon?: Component;
}>();
</script>
