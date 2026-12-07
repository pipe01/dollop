<template>
  <div
    class="group flex cursor-pointer items-center gap-3 rounded-md p-2 font-medium hover:bg-white/6 active:hover:bg-black"
  >
    <div class="relative size-12 overflow-hidden" :class="[rounded ? 'rounded-full' : 'rounded-md']">
      <FallbackImage class="size-full object-cover" :width="48" :height="48" :src="image" />

      <div
        v-if="playable"
        class="absolute inset-0 flex items-center justify-center bg-black/40 not-group-hover:invisible"
      >
        <Play pack="filled" size="md" />
      </div>
    </div>

    <div class="flex min-w-0 flex-col">
      <p class="truncate text-sm font-semibold" :class="{ 'text-brand-600': highlight }">
        <slot name="name" />
      </p>
      <p class="truncate text-sm text-white/75">
        <slot name="subtitle" />
      </p>
    </div>

    <slot name="addon" />
  </div>
</template>

<script lang="ts">
export const estimateSize = 64;
</script>

<script setup lang="ts">
import { Play } from "@boxicons/vue";

import FallbackImage from "../FallbackImage.vue";

defineSlots<{
  name(): any;
  subtitle(): any;
  addon(): any;
}>();

const props = defineProps<{
  image: string | null | undefined;
  highlight?: boolean;
  playable?: boolean;
  rounded?: boolean;
}>();
</script>
