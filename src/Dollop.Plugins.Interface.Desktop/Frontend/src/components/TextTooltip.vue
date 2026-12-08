<template>
  <TooltipRoot :delay-duration="delay" disable-hoverable-content>
    <TooltipTrigger v-bind="$attrs" :as-child>
      <slot />
    </TooltipTrigger>
    <TooltipPortal>
      <TooltipContent
        class="bg-surface-raised animate-fade-in z-100 max-w-120 rounded-sm px-2 py-1 text-sm shadow-lg/50"
        :side-offset="10"
      >
        <template v-if="Array.isArray(text)">
          <p v-for="line in text">{{ line }}</p>
        </template>
        <template v-else>
          {{ text }}
        </template>
      </TooltipContent>
    </TooltipPortal>
  </TooltipRoot>
</template>

<script setup lang="ts">
import { TooltipContent, TooltipPortal, TooltipRoot, TooltipTrigger } from "reka-ui";

defineOptions({ inheritAttrs: false });

defineProps<{
  text: string | string[];
  delay?: number;
  asChild?: boolean;
}>();
</script>
