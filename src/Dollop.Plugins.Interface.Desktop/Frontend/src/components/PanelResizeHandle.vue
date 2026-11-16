<template>
  <div
    class="absolute top-0 z-1 h-full w-2 cursor-col-resize"
    :class="handleSide == 'left' ? '-inset-s-2' : '-inset-e-2'"
    @mousedown="onMouseDown"
  ></div>
</template>

<script setup lang="ts">
import { useEventListener } from "@vueuse/core";

defineProps<{
  handleSide: "left" | "right";
}>();

const emit = defineEmits<{
  (e: "resize", delta: number): void;
}>();

let lastPos: number | null = null;

useEventListener(document, "mousemove", onMouseMove);
useEventListener(document, "mouseup", onMouseUp);

function onMouseDown(e: MouseEvent) {
  lastPos = e.screenX;
}

function onMouseMove(e: MouseEvent) {
  if (lastPos !== null) {
    const delta = e.screenX - lastPos;
    lastPos = e.screenX;

    emit("resize", delta);
  }
}

function onMouseUp() {
  lastPos = null;
}
</script>
