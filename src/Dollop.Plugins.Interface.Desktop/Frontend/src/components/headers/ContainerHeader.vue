<template>
  <div
    class="grid grid-cols-[auto_1fr] gap-4 bg-linear-to-b from-white p-4 pt-20"
    :style="{
      '--tw-gradient-to': hslToCSS(primaryColor),
      '--tw-gradient-from': hslToCSS(primaryColor, primaryColor[2] + 0.3),
    }"
  >
    <FallbackImage
      v-if="!loading"
      ref="cover"
      :src="props.image?.full"
      :width="230"
      :height="230"
      :icon-size="0.3"
      class="self-end rounded-md shadow-xl"
      @click="$emit('imageClick')"
    />
    <div v-else class="size-57.5 rounded-md bg-white/40" />

    <div class="flex flex-col justify-end">
      <span v-if="!loading && $slots.eyebrow" class="mb-3"><slot name="eyebrow" /></span>

      <h1 v-if="!loading" class="group text-5xl font-extrabold">
        <slot name="title" />
      </h1>
      <div v-else class="h-10 w-70 rounded-md bg-white/40"></div>

      <h3 v-if="!loading" class="ms-1 mt-2 text-sm">
        <slot name="subtitle" />
      </h3>
      <div v-else class="mt-2 h-5 w-50 rounded-md bg-white/40"></div>
    </div>
  </div>

  <div
    class="to-surface flex min-h-0 flex-col bg-linear-to-b bg-size-[auto_8.75em] bg-no-repeat p-5"
    :style="{ '--tw-gradient-from': hslToCSS(primaryColor, 0.15) }"
  >
    <div v-if="!loading && $slots.actions" class="mb-6 flex items-center gap-5">
      <slot name="actions" />
    </div>

    <slot />
  </div>
</template>

<script setup lang="ts">
import { computed, useTemplateRef } from "vue";

import { hslToCSS, useVibrantColor } from "@/vibrant";
import FallbackImage from "@/components/FallbackImage.vue";
import type { ImageSet } from "@/rpc.generated";

/**
 * Hero header for album-like pages (albums, playlists, or anything else with a square cover).
 * The default slot is rendered below the header, on top of a gradient matching the cover's color.
 */
const props = defineProps<{
  image: ImageSet | null | undefined;
  /** Whether to show placeholders instead of the image, title, subtitle and actions. */
  loading?: boolean;
}>();

defineEmits<{
  (ev: "imageClick"): void;
}>();

defineSlots<{
  /** Small label shown above the title, e.g. "Playlist". */
  eyebrow?(): any;
  title(): any;
  subtitle?(): any;
  /** Row of buttons shown at the top of the content area. */
  actions?(): any;
  default?(): any;
}>();

const cover = useTemplateRef("cover");
const primaryColor = useVibrantColor(computed(() => cover.value?.img));
</script>
