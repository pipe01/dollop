<template>
  <div class="grid size-full grid-rows-[auto_1fr] ps-2 pt-2">
    <div class="mb-2 px-2">
      <h1 class="mt-2 mb-2 font-bold text-white">Discovery</h1>
    </div>

    <ScrollingContainer>
      <ScrollAreaVirtualizer
        ref="virtualizer"
        :options="items"
        v-slot="{ option, virtualItem: { index } }"
        :estimate-size="estimateSize"
      >
        <CompactListItem v-if="option" :image="option.images.thumbnail ?? option.images.full" rounded>
          <template #name>{{ option.name }}</template>
          <template #subtitle>Artist</template>
        </CompactListItem>
        <CompactListPlaceholder v-else :index />
      </ScrollAreaVirtualizer>
    </ScrollingContainer>
  </div>
</template>

<script setup lang="ts">
import { useTemplateRef } from "vue";
import { ScrollAreaVirtualizer } from "reka-ui";

import ScrollingContainer from "./ScrollingContainer.vue";
import CompactListItem, { estimateSize } from "./items/CompactListItem.vue";
import { useVirtualizedPages } from "@/utils.ts";
import { FinderController } from "@/rpc.generated.ts";
import CompactListPlaceholder from "./items/CompactListPlaceholder.vue";
import { useEmitterOn } from "@/events.ts";

const { items, reset } = useVirtualizedPages(useTemplateRef("virtualizer"), (start, limit) => {
  return FinderController.getSidebarItems(start, limit);
});

useEmitterOn("reload", reset);
</script>
