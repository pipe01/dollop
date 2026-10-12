<template>
  <div class="size-8 rounded-full bg-white flex items-center justify-center cursor-pointer">
    <FontAwesomeIcon :icon="faPlay" class="text-black" />
  </div>
</template>

<script setup lang="ts">
import { faPlay } from '@fortawesome/free-solid-svg-icons/faPlay';
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
</script>
