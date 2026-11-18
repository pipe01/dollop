<template>
  <Panel :style="{ width: size + 'px' }" class="relative">
    <slot />

    <PanelResizeHandle
      :handle-side="side == 'left' ? 'right' : 'left'"
      @resize-start="resizeStartSize = size"
      @resize="onResize"
    />
  </Panel>
</template>

<script setup lang="ts">
import { ref } from "vue";

import Panel from "./Panel.vue";
import PanelResizeHandle from "./PanelResizeHandle.vue";

const props = withDefaults(
  defineProps<{
    side: "left" | "right";
    minSize: number;
    maxSize: number;
    startingSize?: number;
  }>(),
  {
    startingSize: 200,
  },
);

const size = defineModel<number>("size", { default: 0 });
size.value = props.startingSize;

const resizeStartSize = ref<number | null>(null);

function onResize(delta: number) {
  if (resizeStartSize.value === null) return;
  if (props.side == "right") delta *= -1;

  size.value = Math.min(props.maxSize, Math.max(props.minSize, resizeStartSize.value + delta));
}
</script>
