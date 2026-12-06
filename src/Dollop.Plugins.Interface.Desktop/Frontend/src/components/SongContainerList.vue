<template>
  <ScrollingContainer class="me-2" as-child>
    <div v-if="!isLoading && items.length == 0" class="h-full flex flex-col items-center justify-center">
      <p class="mb-3 font-bold">Couldn't find &ldquo;{{ searchQuery }}&rdquo;</p>
      <p class="text-sm text-center">Try searching again using a different spelling or keyword.</p>
    </div>
    <ScrollAreaVirtualizer
      v-else
      ref="virtualizer"
      :options="items"
      v-slot="{ option, virtualItem: { index } }"
      :estimate-size
    >
      <slot :item="option" :index :search-query :is-loading="false" />
    </ScrollAreaVirtualizer>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { useTemplateRef, watch } from "vue";
import { ScrollAreaVirtualizer } from "reka-ui";
import { watchDebounced } from "@vueuse/core";

import { useEmitterOn } from "@/events";
import { useVirtualizedPages, type LibraryItem } from "@/utils";
import { LibraryController, LibraryItemKind, SidebarQuerySortOrder } from "@/rpc.generated.ts";
import ScrollingContainer from "./ScrollingContainer.vue";

defineSlots<{
  default(props: {
    item: LibraryItem | null | undefined;
    index: number;
    searchQuery?: string;
    isLoading: boolean;
  }): any;
}>();

const props = defineProps<{
  estimateSize: number;
  kind?: LibraryItemKind;
  searchQuery?: string;
}>();

const { items, reset, isLoading } = useVirtualizedPages(useTemplateRef("virtualizer"), async (start, limit) => {
  console.log(`Loading ${limit} items starting at ${start}`);

  const result = await LibraryController.getSidebarItems(
    { sortOrder: SidebarQuerySortOrder.Recents, onlyKind: props.kind, query: props.searchQuery },
    start,
    limit,
  );

  console.log(`Got ${result.page.length}, total is ${result.total}`);
  return result;
});

useEmitterOn("reload", reset);
watch(() => props.kind, reset);

watchDebounced(() => props.searchQuery, reset, { debounce: 100 });
</script>
