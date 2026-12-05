<template>
  <ContextMenuContent class="bg-surface-raised z-20 min-w-60 rounded-sm p-1 text-sm shadow-lg shadow-black">
    <slot />
  </ContextMenuContent>
</template>

<script setup lang="ts">
import { ContextMenuContent } from "reka-ui";
</script>
