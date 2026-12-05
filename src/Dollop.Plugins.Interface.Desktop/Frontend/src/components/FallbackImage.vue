<template>
  <img
    v-if="!failed && src"
    v-bind="$attrs"
    class="bg-surface-raised object-cover"
    :src="src"
    :width="width"
    :height="height"
    @error="failed = true"
    :style="{ width: width + 'px', height: height + 'px' }"
    loading="lazy"
  />
  <div
    v-else
    v-bind="$attrs"
    class="bg-surface-raised grid items-center justify-center"
    :style="{ width: width + 'px', height: height + 'px' }"
  >
    <Music class="opacity-50" :width="width ? width * iconSize : 64" :height="height ? height * iconSize : 64" />
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { Music } from "@boxicons/vue";

const { iconSize = 0.5 } = defineProps<{
  src: string | null | undefined;
  width?: number;
  height?: number;
  iconSize?: number;
}>();

const failed = ref(false);
</script>
