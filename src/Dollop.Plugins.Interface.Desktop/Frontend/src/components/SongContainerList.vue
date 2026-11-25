<template>
  <PlaceholderList
    class="grow flex-col overflow-y-scroll"
    orientation="vertical"
    :item-size="itemHeight"
    :items="allItems"
    :query="searchQuery"
    :filter="filter"
    :placeholder-count="placeholderCount"
    @load-more="loadMoreItems"
  >
    <template v-slot:item="{ item, index }">
      <slot :item="item" :index="index" :search-query="searchQuery" :is-loading="isLoading" />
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

import { useEmitterOn } from "@/events";
import { isAlbum, ItemKind, type SongContainer } from "@/utils";
import { LibraryController } from "@/rpc.generated.ts";

defineSlots<{
  default(props: { item: SongContainer | null; index: number; searchQuery?: string, isLoading: boolean }): any;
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
  if (isLoading.value) return;

  console.log("Reloading song container list items");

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

const isLoading = ref(false);
async function loadMoreItems() {
  if (isLoading.value) return;
  isLoading.value = true;

  try {
    console.log(`Loading more items, currently have ${allItems.value.length} out of ${totalItemsCount.value}`);

    const itemsPerPage = 25;
    const { page, total } =
      props.kind == ItemKind.Album
        ? await LibraryController.getAlbums(allItems.value.length, itemsPerPage)
        : await LibraryController.getPlaylists(allItems.value.length, itemsPerPage);

    totalItemsCount.value = total;
    lastSeenCount.value = total;

    console.log(`Got ${page.length}, total is ${total}`);

    allItems.value.push(...page);
    doneLoading.value = allItems.value.length >= total;
  } finally {
    isLoading.value = false;
  }
}

function filter(item: SongContainer, query?: string) {
  return (
    !query ||
    item.title.toLowerCase().includes(query) ||
    (isAlbum(item) && item.artists.some((r) => r.name.toLowerCase().includes(query)))
  );
}
</script>
