<template>
  <section v-if="!hasEverLoaded || !items || items.length > 0" class="w-full max-w-full min-w-0" ref="section">
    <h2 class="mb-3 ps-8 text-2xl font-bold">{{ section.title }}</h2>

    <div class="w-full min-w-0 scrollbar-none overflow-x-auto">
      <PlaceholderList
        class="w-max px-5"
        :item-size="192"
        :items="items ?? []"
        orientation="horizontal"
        :placeholder-count="items ? 0 : maxItems"
      >
        <template #item="{ item }">
          <ItemCard :item="item" :is-loading="isLoading" />
        </template>
      </PlaceholderList>
    </div>
  </section>
</template>

<script setup lang="ts">
import { ref, useTemplateRef } from "vue";
import { useIntersectionObserver } from "@vueuse/core";

import { type LibraryItem } from "@/utils";
import { LibraryController, type HomeScreenSection } from "@/rpc.generated";
import PlaceholderList from "./PlaceholderList.vue";
import ItemCard from "./items/ItemCard.vue";

const props = defineProps<{
  section: HomeScreenSection;
}>();

const maxItems = 15;
const sectionEl = useTemplateRef("section");

const items = ref<LibraryItem[] | null>(null);
const isLoading = ref(false);

let hasEverLoaded = false;
useIntersectionObserver(sectionEl, async ([entry]) => {
  const isVisible = entry?.isIntersecting;
  if (!isVisible || hasEverLoaded) return;

  hasEverLoaded = true;

  isLoading.value = true;
  items.value = await LibraryController.getHomeScreenSectionItems(props.section.id, maxItems);
  isLoading.value = false;
});
</script>
