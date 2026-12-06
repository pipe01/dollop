<template>
  <TooltipRoot :delay-duration="delay">
    <TooltipTrigger v-bind="$attrs">
      <slot />
    </TooltipTrigger>
    <TooltipContent class="bg-surface-raised animate-fade-in z-100 rounded-sm px-2 py-1 text-sm">
      {{ text }}
    </TooltipContent>
  </TooltipRoot>
</template>

<script setup lang="ts">
import { TooltipContent, TooltipRoot, TooltipTrigger } from "reka-ui";

defineOptions({ inheritAttrs: false });

defineProps<{
  text: string;
  delay?: number;
}>();
</script>
