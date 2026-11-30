<template>
  <ContextMenuItem
    class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10"
    :class="{ 'text-red-400': danger }"
  >
    <component v-if="icon" :is="icon" class="me-2 inline" size="xs" />
    <slot />
  </ContextMenuItem>
</template>

<script setup lang="ts">
import type { Component } from "vue";
import { ContextMenuItem } from "reka-ui";

defineProps<{
  icon?: Component;
  danger?: boolean;
}>();
</script>
