<template>
  <div class="p-4" v-if="app.playerState?.song">
    <div class="flex items-center">
      <button aria-label="Close Now Playing" class="cursor-pointer text-white/50 hover:text-white/80">
        <DockRightArrow />
      </button>

      <h4>{{ app.playerState.song.title }}</h4>
    </div>
  </div>
</template>

<script setup lang="ts">
import { DockRightArrow } from '@boxicons/vue';

import { useAppStore } from '@/state/app';

const app = useAppStore();
</script>
