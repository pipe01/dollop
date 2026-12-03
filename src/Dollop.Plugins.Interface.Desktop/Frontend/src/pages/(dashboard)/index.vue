<template>
  <ScrollingContainer class="flex min-w-0 flex-col gap-4 py-6">
    <HomeSection
      v-for="(section, index) in sections"
      :key="(section?.id ?? index.toString()) + reloadCounter"
      :section="section"
    />
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { useAsyncState } from "@vueuse/core";

import { LibraryController, type HomeScreenSection } from "@/rpc.generated";
import { useEmitterOn } from "@/events";
import HomeSection from "@/components/HomeSection.vue";
import ScrollingContainer from "@/components/ScrollingContainer.vue";

const { state: sections } = useAsyncState<(HomeScreenSection | undefined)[]>(
  () => LibraryController.getHomeScreenSections(),
  Array.from({ length: 5 }),
);

const reloadCounter = ref(0);
useEmitterOn("reload", async () => {
  // Don't re-execute the useAsyncState because that will momentarily make the sections array empty,
  // messing with the scroll state.
  sections.value = await LibraryController.getHomeScreenSections();
  reloadCounter.value++;
});
</script>
