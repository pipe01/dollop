<template>
  <slot v-if="items.length == 0 && query && false" name="empty" />
  <ScrollAreaRoot v-else class="min-h-0 min-w-0" :scroll-hide-delay="800">
    <ScrollAreaViewport ref="viewport" :class="orientation == 'vertical' ? 'absolute inset-0 pe-2' : 'relative w-full'">
      <ScrollAreaVirtualizer
        ref="virtualizer"
        v-slot="{ option, virtualItem }"
        :options="items"
        :estimate-size="itemSize"
        :horizontal="orientation == 'horizontal'"
      >
        <slot name="item" :item="option ?? null" :index="virtualItem.index" />
      </ScrollAreaVirtualizer>
    </ScrollAreaViewport>
    <Scrollbar v-if="!hideScrollbar" :orientation />
  </ScrollAreaRoot>
</template>

<script setup lang="ts" generic="T extends { id: string }, TQuery">
import { useTemplateRef, watch } from "vue";
import { ScrollAreaRoot, ScrollAreaViewport, ScrollAreaVirtualizer } from "reka-ui";
import { useScroll, watchDebounced } from "@vueuse/core";
import Scrollbar from "./Scrollbar.vue";

defineSlots<{
  item(props: { item: T | null; index: number }): any;
  empty(): any;
}>();

const props = defineProps<{
  itemSize: number;
  items: (T | undefined)[];
  orientation: "vertical" | "horizontal";
  filter?: (item: T, query?: TQuery) => boolean;
  query?: TQuery;
  hideScrollbar?: boolean;
}>();

const emit = defineEmits<{
  (ev: "loadRange", start: number, count: number): void;
}>();

const virtualizer = useTemplateRef("virtualizer");
const viewport = useTemplateRef("viewport");

// useVirtualizedPages(() => virtualizer.value?.virtualizer, async (start, limit) => {

// })

// const filteredItems = computed(() =>
//   props.filter ? props.items.filter((i) => i && props.filter!(i, props.query)) : props.items,
// );

const perPage = 30;
const requestedPages = new Set<number>();
const pendingPages = new Set<number>();

function requestPage(page: number) {
  if (requestedPages.has(page)) return;
  requestedPages.add(page);

  console.log("Requesting page", page);
  emit("loadRange", page * perPage, perPage);
}

const { x, y } = useScroll(() => viewport.value?.viewportElement);
watchDebounced(
  () => [x.value, y.value],
  () => pendingPages.forEach(requestPage),
  { debounce: 125, immediate: true },
);

watch(
  () => virtualizer.value?.virtualizer.getVirtualIndexes(),
  (items) => {
    if (!items?.length) return;

    const firstVisiblePage = Math.floor(items[0] / perPage);
    const lastVisiblePage = Math.floor(items[items.length - 1] / perPage);

    pendingPages.clear();
    for (let i = firstVisiblePage; i <= lastVisiblePage; i++) {
      pendingPages.add(i);
    }
  },
);
</script>
