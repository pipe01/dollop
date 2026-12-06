<template>
  <div class="grid grid-cols-[auto_1fr] items-center gap-3 p-2" data-testid="sidebar-album-placeholder">
    <div class="size-12 rounded-md bg-white/30" />

    <div class="flex min-w-0 flex-col gap-2">
      <div
        class="h-3 truncate rounded-sm bg-white/30 text-sm"
        :style="{ width: 50 + (Math.sin(index) + 1) * 50 + 'px' }"
      ></div>
      <div
        class="h-3 truncate rounded-sm bg-white/30 text-sm"
        :style="{ width: 30 + (Math.cos(index * 3) + 1) * 30 + 'px' }"
      ></div>
    </div>
  </div>
</template>

<script setup lang="ts">
const { index = 0 } = defineProps<{
  index?: number;
}>();
</script>
