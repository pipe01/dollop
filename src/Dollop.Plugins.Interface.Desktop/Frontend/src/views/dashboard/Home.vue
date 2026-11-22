<template>
  <div class="flex min-w-0 flex-col gap-4 py-6">
    <HomeSection v-for="section in sections" :key="section.id + reloadCounter" :section="section" />
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { useAsyncState } from "@vueuse/core";

import { LibraryController } from "@/rpc.generated";
import { useEmitterOn } from "@/events";
import HomeSection from "@/components/HomeSection.vue";

const { state: sections } = useAsyncState(() => LibraryController.getHomeScreenSections(), []);

const reloadCounter = ref(0);
useEmitterOn("reload", async () => {
  // Don't re-execute the useAsyncState because that will momentarily make the sections array empty,
  // messing with the scroll state.
  sections.value = await LibraryController.getHomeScreenSections();
  reloadCounter.value++;
});
</script>
