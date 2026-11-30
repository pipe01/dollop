<template>
  <div v-if="!isLoading && !artist" class="flex h-full flex-col items-center justify-center">
    <AlertCircle size="xl" />
    <h1 class="mt-6 text-3xl font-bold">Couldn't find that artist</h1>
    <h2 class="mt-2">Search for something else?</h2>
  </div>
  <div v-else-if="artist" class="h-full w-full" ref="container">
    <header
      class="bg-brand-800 flex h-4/10 w-full flex-col bg-cover bg-center px-5"
      :style="{
        backgroundImage: `linear-gradient(to top, rgba(0,0,0,.6), transparent 60%), url(${primaryImage.blobUrl})`,
      }"
    >
      <div class="mt-auto">
        <!-- The h1 needs to be inside an element because of fitty -->
        <h1 class="font-extrabold" ref="nameBig">{{ artist.name }}</h1>
      </div>
    </header>

    <div
      class="to-surface flex min-h-0 flex-col bg-linear-to-b bg-size-[auto_13em] bg-no-repeat p-5 pb-90"
      :style="{ '--tw-gradient-from': hslToCSS([0, 0, 0.2]) }"
    >
      <section>
        <h2 class="text-2xl font-bold">Most played</h2>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, useTemplateRef, watch } from "vue";
import { AlertCircle } from "@boxicons/vue";
import { useAsyncState, useResizeObserver } from "@vueuse/core";
import fitty, { type FittyInstance } from "fitty";

import { LibraryController } from "@/rpc.generated";
import { hslToCSS, useVibrantColor } from "@/vibrant";

const props = defineProps<{
  id: string;
}>();

const { state: artist, isLoading } = useAsyncState(() => LibraryController.getArtist(props.id), null);
const primaryImage = useVibrantColor(computed(() => artist.value?.primaryImage.full));

const containerEl = useTemplateRef("container");
const nameBigEl = useTemplateRef("nameBig");
let fitter: FittyInstance | null = null;
watch(nameBigEl, (el) => {
  if (el) {
    fitter = fitty(el, {
      maxSize: 96,
      multiLine: false,
    });
  }
});
onBeforeUnmount(() => {
  if (fitter) fitter.unsubscribe();
});
useResizeObserver(containerEl, () => fitter?.fit());
</script>
