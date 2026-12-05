<template>
  <header
    ref="header"
    class="bg-brand-800 flex h-4/10 min-h-60 w-full flex-col items-center bg-cover bg-center px-5"
    :style="{
      backgroundImage: `linear-gradient(to top, rgba(0,0,0,.6), transparent 60%), url(${primaryImage.blobUrl})`,
    }"
  >
    <ItemContextMenu :target="menuTarget">
      <div class="mt-auto w-full max-w-[1920px]">
        <!-- The h1 needs to be inside an element because of fitty -->
        <h1 class="font-extrabold" ref="nameBig">{{ name }}</h1>
      </div>
    </ItemContextMenu>
  </header>

  <div
    class="to-surface flex min-h-0 flex-col items-center bg-linear-to-b bg-size-[auto_11em] bg-no-repeat p-5 pb-30"
    :style="{ '--tw-gradient-from': hslToCSS(primaryImage.color, 0.2) }"
  >
    <div class="min-h-0 w-full max-w-[1920px]">
      <div v-if="$slots.actions" class="mb-6 flex items-stretch gap-5">
        <slot name="actions" />
      </div>

      <slot />
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, useTemplateRef, watch } from "vue";
import { useResizeObserver } from "@vueuse/core";
import fitty, { type FittyInstance } from "fitty";

import { hslToCSS, useVibrantColor } from "@/vibrant";
import ItemContextMenu from "@/components/contextMenu/ItemContextMenu.vue";
import type { MenuTarget } from "@/components/contextMenu/types";

/**
 * Hero header for artist pages: a wide background image with the artist's name fitted on top.
 * The default slot is rendered below the header, on top of a gradient matching the image's color.
 */
const props = defineProps<{
  name: string;
  /** URL of the full-size artist image. */
  image: string | null | undefined;
  /** Context menu target for the artist's name, if any. */
  menuTarget?: MenuTarget | null;
}>();

defineSlots<{
  /** Row of buttons shown at the top of the content area. */
  actions?(): any;
  default?(): any;
}>();

const primaryImage = useVibrantColor(computed(() => props.image));

const headerEl = useTemplateRef("header");
const nameBigEl = useTemplateRef("nameBig");
let fitter: FittyInstance | null = null;
watch(nameBigEl, (el) => {
  fitter?.unsubscribe();
  fitter = el ? fitty(el, { maxSize: 96, multiLine: false }) : null;
});
onBeforeUnmount(() => fitter?.unsubscribe());
useResizeObserver(headerEl, () => fitter?.fit());
watch(
  () => props.name,
  () => fitter?.fit(),
  { flush: "post" },
);
</script>
