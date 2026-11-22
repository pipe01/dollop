<template>
  <div class="flex min-w-0 flex-col gap-4 py-6">
    <section v-for="(section, sectionIndex) in sections" :key="section.id" class="w-full max-w-full min-w-0">
      <h2 class="mb-3 ps-8 text-2xl font-bold">{{ section.title }}</h2>

      <div class="w-full min-w-0 scrollbar-none overflow-x-auto">
        <PlaceholderList
          class="w-max px-5"
          :item-size="192"
          :items="sectionItems[sectionIndex] ?? []"
          orientation="horizontal"
          :placeholder-count="sectionItems[sectionIndex] ? 0 : itemsPerRow"
        >
          <template #item="{ item }">
            <ItemCard :item="item" />
          </template>
        </PlaceholderList>
      </div>
    </section>
  </div>
</template>

<script setup lang="ts">
import { useAsyncState } from "@vueuse/core";
import { ref, watch } from "vue";

import { LibraryController } from "@/rpc.generated";
import { useEmitterOn } from "@/events";
import PlaceholderList from "@/components/PlaceholderList.vue";
import ItemCard from "@/components/items/ItemCard.vue";

const itemsPerRow = 15;

const { state: sections } = useAsyncState(() => LibraryController.getHomeScreenSections(), []);

const sectionItems = ref<Awaited<ReturnType<typeof LibraryController.getHomeScreenSectionItems>>[]>([]);

useEmitterOn("reload", async () => {
  sectionItems.value = [];

  // Don't re-execute the useAsyncState because that will momentarily make the sections array empty,
  // messing with the scroll state.
  sections.value = await LibraryController.getHomeScreenSections();
});

watch(sections, (sections) => {
  for (let i = 0; i < sections.length; i++) {
    const section = sections[i];

    LibraryController.getHomeScreenSectionItems(section.id, itemsPerRow).then((items) => {
      sectionItems.value[i] = items;
    });
  }
});
</script>
