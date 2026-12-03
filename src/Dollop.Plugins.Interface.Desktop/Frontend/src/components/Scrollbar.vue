<template>
  <Transition name="scrollbar-fade">
    <ScrollAreaScrollbar
      :orientation
      class="z-20 flex touch-none data-[orientation=horizontal]:h-2 data-[orientation=horizontal]:flex-col data-[orientation=vertical]:w-2"
    >
      <ScrollAreaThumb
        class="relative flex-1 rounded-[10px] bg-white/30 transition-colors hover:bg-white/50 active:bg-white/70"
      />
    </ScrollAreaScrollbar>
  </Transition>
</template>

<script setup lang="ts">
import { ScrollAreaScrollbar, ScrollAreaThumb } from "reka-ui";

defineProps<{
  orientation: "vertical" | "horizontal";
}>();
</script>
