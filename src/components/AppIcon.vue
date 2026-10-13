<template>
  <div class="bg-white rounded-full aspect-square flex items-center justify-center size-12" :style="{ transform: `scale(${size})` }">
    <FontAwesomeIcon :icon="faDroplet" class="text-black rotate-35" size="2x" />
  </div>
</template>

<script setup lang="ts">
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome';
import { faDroplet } from "@fortawesome/free-solid-svg-icons/faDroplet";

defineProps({
  size: {
    type: Number,
    default: 1,
  }
})
</script>
