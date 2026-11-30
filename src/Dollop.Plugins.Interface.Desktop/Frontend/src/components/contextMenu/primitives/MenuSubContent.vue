<template>
  <ContextMenuSubContent class="bg-surface-raised min-w-60 rounded-sm p-1 text-sm shadow-lg shadow-black">
    <slot />
  </ContextMenuSubContent>
</template>

<script setup lang="ts">
import { ContextMenuSubContent } from "reka-ui";
</script>
