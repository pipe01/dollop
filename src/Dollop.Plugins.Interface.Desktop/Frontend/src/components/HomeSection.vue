<template>
  <section
    v-if="!section || !hasEverLoaded || !items || items.length > 0"
    class="w-full max-w-full min-w-0"
    ref="section"
  >
    <h2 v-if="section" class="mb-3 ps-8 text-2xl font-bold">{{ section.title }}</h2>
    <div v-else class="ms-8 mb-3 h-8 w-50 animate-pulse rounded-md bg-white/30" />

    <div class="flex w-full min-w-0 scrollbar-none px-5" :class="[section ? 'overflow-x-auto' : 'overflow-x-hidden']">
      <ItemCard v-for="item in items" class="shrink-0 w-48" :item="item" :is-loading="isVisible" />
    </div>
  </section>
</template>

<script setup lang="ts">
import { ref, useTemplateRef, watch } from "vue";
import { useIntersectionObserver } from "@vueuse/core";

import { type LibraryItem } from "@/utils";
import { LibraryController, type HomeScreenSection } from "@/rpc.generated";
import ItemCard from "./items/ItemCard.vue";

const props = defineProps<{
  section: HomeScreenSection | undefined;
}>();

const maxItems = 15;
const sectionEl = useTemplateRef("section");

const items = ref<(LibraryItem | undefined)[]>(Array.from({ length: maxItems }));
const isLoading = ref(false);

let hasEverLoaded = false;
const isVisible = ref(false);

async function load() {
  if (!props.section || hasEverLoaded) return;
  hasEverLoaded = true;

  isLoading.value = true;
  items.value = await LibraryController.getHomeScreenSectionItems(props.section.id, maxItems);
  isLoading.value = false;
}

useIntersectionObserver(sectionEl, async ([entry]) => {
  isVisible.value = entry?.isIntersecting;
  if (isVisible.value) load();
});

watch(
  () => props.section,
  () => {
    if (isVisible.value) load();
  },
);
</script>
