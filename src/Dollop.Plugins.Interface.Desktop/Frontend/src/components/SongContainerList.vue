<template>
  <PlaceholderList
    :key="reloadCounter"
    class="min-h-0 grow"
    orientation="vertical"
    :item-size="itemHeight"
    :items="allItems"
    :query="searchQuery"
    @load-range="loadItems"
  >
    <template v-slot:item="{ item, index }">
      <slot :item="item" :index="index" :search-query="searchQuery" :is-loading="currentlyLoading > 0" />
    </template>

    <template v-slot:empty>
      <div v-if="doneLoading" class="my-auto self-center px-3 text-center">
        <p class="mb-3 font-bold">Couldn't find &ldquo;{{ searchQuery }}&rdquo;</p>
        <p class="text-sm">Try searching again using a different spelling or keyword.</p>
      </div>
    </template>
  </PlaceholderList>
</template>

<script setup lang="ts">
import { ref, watch } from "vue";

import PlaceholderList from "./PlaceholderList.vue";

import { useEmitterOn } from "@/events";
import { type LibraryItem } from "@/utils";
import { LibraryController, LibraryItemKind, SidebarQuerySortOrder } from "@/rpc.generated.ts";
import { watchDebounced } from "@vueuse/core";

defineSlots<{
  default(props: { item: LibraryItem | null; index: number; searchQuery?: string; isLoading: boolean }): any;
}>();

const props = defineProps<{
  kind?: LibraryItemKind;
  itemHeight: number;
  searchQuery?: string;
}>();

const initialPlaceholders = 100;

const allItems = ref<(LibraryItem | undefined)[]>(Array.from({ length: initialPlaceholders }));
const doneLoading = ref(false);
const reloadCounter = ref(0);

function reset() {
  if (currentlyLoading.value > 0) return;

  console.log("Reloading song container list items");

  doneLoading.value = false;
  allItems.value = Array.from({ length: initialPlaceholders });

  reloadCounter.value++;
}

useEmitterOn("reload", reset);
watch(() => props.kind, reset);

watchDebounced(() => props.searchQuery, reset, { debounce: 100 });

const currentlyLoading = ref(0);
async function loadItems(start: number, count: number) {
  currentlyLoading.value++;

  try {
    console.log(`Loading items starting at ${start}`);

    const { page, total } = await LibraryController.getSidebarItems(
      { sortOrder: SidebarQuerySortOrder.Recents, onlyKind: props.kind, query: props.searchQuery },
      start,
      count,
    );

    console.log(`Got ${page.length}, total is ${total}`);

    allItems.value.length = total;

    for (let i = 0; i < page.length; i++) {
      const item = page[i];
      allItems.value[start + i] = item;
    }

    doneLoading.value = allItems.value.length >= total;
  } finally {
    currentlyLoading.value--;
  }
}
</script>
