<template>
  <div
    class="group flex aspect-square size-12 items-center justify-center rounded-full bg-white"
    :style="{ transform: `scale(${size})` }"
  >
    <FontAwesomeIcon
      :icon="faDroplet"
      class="rotate-35 text-black transition-colors group-hover:text-blue-600"
      size="2x"
    />
  </div>
</template>

<script setup lang="ts">
import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faDroplet } from "@fortawesome/free-solid-svg-icons/faDroplet";

defineProps({
  size: {
    type: Number,
    default: 1,
  },
});
</script>
