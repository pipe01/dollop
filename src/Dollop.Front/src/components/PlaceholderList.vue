<template>
  <div ref="scroller" class="relative flex flex-col overflow-y-scroll">
    <slot v-if="placeholderCount == 0 && filteredItems.length == 0 && query" name="empty" />

    <template
      v-else
      v-for="i in filteredItems.length + placeholderCount"
      :key="JSON.stringify(filteredItems[i - 1]?.libraryID)"
    >
      <div v-if="i - 1 >= filteredItems.length || filter(filteredItems[i - 1], query)">
        <slot name="item" :item="i - 1 < filteredItems.length ? filteredItems[i - 1] : null" :index="i - 1" />
      </div>
    </template>
  </div>
</template>

<script setup lang="ts" generic="T extends { libraryID: string }, TQuery">
import { computed, nextTick, useTemplateRef, watch } from "vue";
import { useScroll } from "@vueuse/core";

const slots = defineSlots<{
  item(props: { item: T | null; index: number }): any;
  empty(): any;
}>();

const props = defineProps<{
  itemHeight: number;
  items: T[];
  placeholderCount: number;
  filter: (item: T, query?: TQuery) => boolean;
  query?: TQuery;
}>();

const emit = defineEmits<{
  (ev: "loadMore"): void;
}>();

const filteredItems = computed(() => props.items.filter((i) => props.filter(i, props.query)));

const scroller = useTemplateRef("scroller");

const loadMargin = 400;

const { y: scrollTop } = useScroll(scroller);

watch([scroller, scrollTop, filteredItems, () => props.placeholderCount], () => {
  nextTick(() => {
    if (!scroller.value || props.placeholderCount == 0) return;

    const loadedSize = props.itemHeight * filteredItems.value.length;

    const size = scroller.value.getBoundingClientRect();

    if (loadedSize - size.height - loadMargin <= scrollTop.value) {
      emit("loadMore");
    }
  });
});
</script>
