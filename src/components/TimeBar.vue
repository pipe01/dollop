<template>
  <div class="flex items-center">
    <span class="text-xs text-[#b3b3b3]">{{ position != null && duration != null ? formatDurationShort(position) : '--:--' }}</span>
    <div class="bg-[#4d4d4d] h-1 rounded-full grow mx-2">
      
    </div>
    <span class="text-xs text-[#b3b3b3]">{{ position != null && duration != null ? formatDurationShort(duration) : '--:--' }}</span>
  </div>
</template>

<script setup lang="ts">
import { formatDurationShort } from '@/utils';

defineProps<{
  duration?: number,
  position?: number,
}>();
</script>
