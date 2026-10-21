<template>
  <PlaceholderList
    class="grow"
    :item-height="itemHeight"
    :items="allItems"
    :query="searchQuery"
    :filter="filter"
    :placeholder-count="placeholderCount"
    @load-more="loadMoreItems"
  >
    <template v-slot:item="{ item, index }">
      <slot :item="item" :index="index" :search-query="searchQuery" />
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
import { computed, ref, watch } from "vue";

import PlaceholderList from "./PlaceholderList.vue";

import { libraryGetAlbums, libraryGetPlaylists } from "@/generated/commands";
import { useEmitterOn } from "@/events";
import { ItemKind } from "@/generated/types";
import { isAlbum, type SongContainer } from "@/utils";

defineSlots<{
  default(props: { item: SongContainer | null; index: number; searchQuery?: string }): any;
}>();

const props = defineProps<{
  kind: ItemKind;
  itemHeight: number;
  searchQuery?: string;
}>();

const totalItemsCount = ref<number>();
const lastSeenCount = ref<number>(); // same as totalItemsCount but it won't be reset on reload unless the kind changes
const allItems = ref<SongContainer[]>([]);
const doneLoading = ref(false);

const placeholderCount = computed(() =>
  doneLoading.value
    ? 0
    : totalItemsCount.value !== undefined && totalItemsCount.value > allItems.value.length
      ? totalItemsCount.value - allItems.value.length
      : (lastSeenCount.value ?? 30),
);

function reset() {
  if (isLoading) return;

  console.log("Reloading sidebar items");

  doneLoading.value = false;
  totalItemsCount.value = undefined;
  allItems.value.length = 0;

  loadMoreItems();
}

useEmitterOn("reload", reset);
watch(
  () => props.kind,
  () => {
    lastSeenCount.value = undefined;
    reset();
  },
);

let isLoading = false;
async function loadMoreItems() {
  if (isLoading) return;
  isLoading = true;

  try {
    console.log(`Loading more items, currently have ${allItems.value.length} out of ${totalItemsCount.value}`);

    const itemsPerPage = 25;
    const [items, totalCount] =
      props.kind == "Album"
        ? await libraryGetAlbums(allItems.value.length, itemsPerPage)
        : await libraryGetPlaylists(allItems.value.length, itemsPerPage);

    totalItemsCount.value = totalCount;
    lastSeenCount.value = totalCount;

    console.log(`Got ${items.length}, total is ${totalCount}`);

    allItems.value.push(...items);
    doneLoading.value = allItems.value.length >= totalCount;
  } finally {
    isLoading = false;
  }
}

function filter(item: SongContainer, query?: string) {
  return (
    !query ||
    item.title.toLowerCase().includes(query) ||
    (isAlbum(item) && item.artists.some((r) => r.toLowerCase().includes(query)))
  );
}
</script>
