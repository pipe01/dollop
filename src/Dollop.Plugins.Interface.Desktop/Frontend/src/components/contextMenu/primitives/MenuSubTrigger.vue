<template>
  <ContextMenuSubTrigger class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10">
    <component v-if="icon" :is="icon" class="me-2 inline" size="xs" />
    <slot />
    <CaretRight class="ms-auto -me-1" size="sm" />
  </ContextMenuSubTrigger>
</template>

<script setup lang="ts">
import type { Component } from "vue";
import { ContextMenuSubTrigger } from "reka-ui";
import { CaretRight } from "@boxicons/vue";

defineProps<{
  icon?: Component;
}>();
</script>
