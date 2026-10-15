<template>
  <div class="size-8 rounded-full bg-white flex items-center justify-center cursor-pointer">
    <FontAwesomeIcon :icon="playing ? faPause : faPlay" class="text-black" />
  </div>
</template>

<script setup lang="ts">
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faPlay } from '@fortawesome/free-solid-svg-icons/faPlay';
import { faPause } from '@fortawesome/free-solid-svg-icons/faPause';

defineProps<{
  playing: boolean,
}>();
</script>
