<template>
  <div
    class="absolute top-0 z-1 h-full w-2 cursor-col-resize"
    :class="handleSide == 'left' ? '-inset-s-2' : '-inset-e-2'"
    @pointerdown="onMouseDown"
  ></div>
</template>

<script setup lang="ts">
import { useEventListener } from "@vueuse/core";

defineProps<{
  handleSide: "left" | "right";
}>();

const emit = defineEmits<{
  (e: "resizeStart"): void;
  (e: "resize", delta: number): void;
}>();

let startPos: number | null = null;

useEventListener(document, "mousemove", onMouseMove);
useEventListener(document, "mouseup", onMouseUp);

function onMouseDown(e: PointerEvent) {
  (e.target as HTMLElement).setPointerCapture(e.pointerId);

  startPos = e.screenX;
  emit("resizeStart");
}

function onMouseMove(e: MouseEvent) {
  if (startPos !== null) {
    emit("resize", e.screenX - startPos);
  }
}

function onMouseUp() {
  startPos = null;
}
</script>
