<template>
  <div ref="scroller" class="relative flex">
    <slot v-if="placeholderCount == 0 && filteredItems.length == 0 && query" name="empty" />

    <template
      v-else
      v-for="i in filteredItems.length + placeholderCount"
      :key="JSON.stringify(filteredItems[i - 1]?.id)"
    >
      <div v-if="!filter || i - 1 >= filteredItems.length || filter(filteredItems[i - 1], query)">
        <slot name="item" :item="i - 1 < filteredItems.length ? filteredItems[i - 1] : null" :index="i - 1" />
      </div>
    </template>
  </div>
</template>

<script setup lang="ts" generic="T extends { id: string }, TQuery">
import { computed, nextTick, useTemplateRef, watch } from "vue";
import { useScroll } from "@vueuse/core";

const slots = defineSlots<{
  item(props: { item: T | null; index: number }): any;
  empty(): any;
}>();

const props = defineProps<{
  itemSize: number;
  items: T[];
  orientation: "vertical" | "horizontal";
  placeholderCount: number;
  filter?: (item: T, query?: TQuery) => boolean;
  query?: TQuery;
}>();

const emit = defineEmits<{
  (ev: "loadMore"): void;
}>();

const filteredItems = computed(() =>
  props.filter ? props.items.filter((i) => props.filter!(i, props.query)) : props.items,
);

const scroller = useTemplateRef("scroller");

const loadMargin = 400;

const { x: scrollLeft, y: scrollTop } = useScroll(scroller);
const axisScroll = computed(() => (props.orientation === "vertical" ? scrollTop.value : scrollLeft.value));

watch([scroller, axisScroll, filteredItems, () => props.placeholderCount], () => {
  nextTick(() => {
    if (!scroller.value || props.placeholderCount == 0) return;

    const loadedSize = props.itemSize * filteredItems.value.length;

    const size = scroller.value.getBoundingClientRect();
    const axisSize = props.orientation === "vertical" ? size.height : size.width;

    if (loadedSize - axisSize - loadMargin <= axisScroll.value) {
      emit("loadMore");
    }
  });
});
</script>
