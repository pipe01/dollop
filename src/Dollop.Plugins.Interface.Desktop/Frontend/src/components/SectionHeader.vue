<template>
  <div class="mb-3 flex items-baseline gap-3">
    <h2 class="text-2xl font-bold">
      <slot name="title" :title>{{ title }}</slot>
    </h2>
    <span v-if="count != null" class="text-sm text-white/50 tabular-nums">{{ count }}</span>
    <slot />
    <button
      v-if="seeAll"
      class="ms-auto flex cursor-pointer items-center text-sm font-semibold text-white/60 hover:text-white hover:underline"
      @click="$emit('seeAll')"
    >
      See all
      <ChevronRight :width="16" :height="16" />
    </button>
  </div>
</template>

<script setup lang="ts">
import { ChevronRight } from "@boxicons/vue";

defineSlots<{
  default(): any;
  title(props: { title: string }): any;
}>();

defineEmits<{
  (ev: "seeAll"): void;
}>();

defineProps<{
  title: string;
  href?: string;
  count?: number;
  seeAll?: boolean;
}>();
</script>
