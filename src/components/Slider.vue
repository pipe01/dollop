<template>
  <div
    class="group relative flex h-4 cursor-pointer items-center"
    @pointerdown="onPointerDown"
    @pointermove="onPointerMove"
    @pointerup="onPointerUp"
    @pointercancel="grabbingAt = null"
    @lostpointercapture="grabbingAt = null"
  >
    <div class="pointer-events-none h-1 w-full overflow-hidden rounded-full bg-[#4d4d4d]">
      <div
        class="h-full rounded-e-full bg-white group-hover:bg-blue-500"
        :style="{ width: clampedValue * 100 + '%' }"
      ></div>
    </div>

    <div
      class="pointer-events-none invisible absolute top-1/2 size-3 -translate-1/2 rounded-full bg-white group-hover:visible"
      :style="{ left: clampedValue * 100 + '%' }"
    ></div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";

const props = defineProps({
  updateOnRelease: Boolean,
});

const value = defineModel<number>({ required: true });

const grabbingAt = ref<number | null>(null);

const clampedValue = computed(() => Math.min(1, Math.max(0, grabbingAt.value ?? value.value)));

function updateGrabPosition(e: MouseEvent) {
  const pos = e.offsetX / (e.target as HTMLElement).getBoundingClientRect().width;
  const clamped = Math.min(1, Math.max(0, pos));

  grabbingAt.value = clamped;

  if (!props.updateOnRelease || e.type === "pointerup") {
    value.value = clamped;
  }
}

function onPointerDown(e: PointerEvent) {
  if (e.button === 0) {
    (e.target as HTMLElement).setPointerCapture(e.pointerId);
    updateGrabPosition(e);
  }
}

function onPointerMove(e: PointerEvent) {
  if (grabbingAt.value !== null) {
    updateGrabPosition(e);
  }
}

function onPointerUp(e: PointerEvent) {
  if (grabbingAt.value !== null) {
    updateGrabPosition(e);
    grabbingAt.value = null;
  }
}
</script>
