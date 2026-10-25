<template>
  <img v-if="!failed" v-bind="$attrs" :src="src" :width="width" :height="height" @error="failed = true" />
  <div v-else v-bind="$attrs" class="grid items-center justify-center bg-[#282828]">
    <Music size="lg" class="opacity-50" />
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { Music } from "@boxicons/vue";

defineProps<{
  src: string;
  width?: number;
  height?: number;
}>();

const failed = ref(false);
</script>
