<template>
  <div
    class="flex size-8 cursor-pointer items-center justify-center rounded-full bg-white transition-transform duration-100 hover:scale-107 active:scale-100 active:brightness-75"
  >
    <FontAwesomeIcon :icon="playing ? faPause : faPlay" class="text-black" />
  </div>
</template>

<script setup lang="ts">
import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";
import { faPause } from "@fortawesome/free-solid-svg-icons/faPause";

defineProps<{
  playing: boolean;
}>();
</script>
