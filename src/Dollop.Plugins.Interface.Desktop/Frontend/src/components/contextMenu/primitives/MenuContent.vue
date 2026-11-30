<template>
  <ContextMenuContent class="bg-surface-raised min-w-60 rounded-sm p-1 text-sm shadow-lg shadow-black">
    <slot />
  </ContextMenuContent>
</template>

<script setup lang="ts">
import { ContextMenuContent } from "reka-ui";
</script>
