<template>
  <Panel :style="{ width: size + 'px' }">
    <PanelResizeHandle v-if="side != 'center'" :handle-side="side == 'left' ? 'right' : 'left'" @resize="onResize" />
  </Panel>
</template>

<script setup lang="ts">
import Panel from './Panel.vue';
import PanelResizeHandle from './PanelResizeHandle.vue';

const size = defineModel<number>("size", { default: 200 });

const props = defineProps<{
  side: "left" | "center" | "right",
  minSize: number,
  maxSize: number,
}>();

function onResize(delta: number) {
  if (props.side == "right")
    delta *= -1;

  size.value = Math.min(props.maxSize, Math.max(props.minSize, size.value + delta));
}
</script>
