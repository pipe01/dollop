<template>
  <div class="flex items-center">
    <span class="w-10 text-end text-xs text-[#b3b3b3]">{{ enabled ? formatDurationShort(position!) : "--:--" }}</span>

    <div
      class="group relative mx-2 flex h-4 grow cursor-pointer items-center"
      :class="{ 'pointer-events-none': !enabled }"
      @pointerdown="onMouseDown"
      @pointermove="onMouseMove"
      @pointerup="grabbingAt = null"
      @pointercancel="grabbingAt = null"
      @lostpointercapture="grabbingAt = null"
    >
      <div class="pointer-events-none h-1 w-full overflow-hidden rounded-full bg-[#4d4d4d]">
        <div
          class="h-full rounded-e-full bg-white group-hover:bg-green-500"
          :style="{ width: (grabbingAt ?? completedRatio) * 100 + '%' }"
        ></div>
      </div>

      <div
        class="pointer-events-none invisible absolute top-1/2 size-3 -translate-1/2 rounded-full bg-white group-hover:visible"
        :style="{ left: (grabbingAt ?? completedRatio) * 100 + '%' }"
      ></div>
    </div>

    <span @click="timeLeftMode = !timeLeftMode" class="w-10 text-xs text-[#b3b3b3]">{{
      enabled
        ? timeLeftMode
          ? "-" + formatDurationShort(duration! - position!)
          : formatDurationShort(duration!)
        : "--:--"
    }}</span>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";

import { formatDurationShort } from "@/utils";
import { useThrottleFn } from "@vueuse/core";

const emit = defineEmits<{
  (ev: "seek", position: number): void;
}>();

const props = defineProps<{
  duration?: number;
  position?: number;
}>();

const enabled = computed(() => props.position != null && props.duration != null);

const timeLeftMode = ref(false);

const completedRatio = computed(() => (!enabled.value ? 0 : props.position! / props.duration!));

const grabbingAt = ref<number | null>(null);
const throttledSeek = useThrottleFn(() => grabbingAt.value && emit("seek", props.duration! * grabbingAt.value), 200);

function updateGrabPosition(e: MouseEvent) {
  const pos = e.offsetX / (e.target as HTMLElement).getBoundingClientRect().width;

  grabbingAt.value = Math.min(1, Math.max(0, pos));
}

function onMouseDown(e: PointerEvent) {
  if (e.button === 0) {
    (e.target as HTMLElement).setPointerCapture(e.pointerId);
    updateGrabPosition(e);

    throttledSeek();
  }
}

function onMouseMove(e: PointerEvent) {
  if (grabbingAt.value !== null) {
    updateGrabPosition(e);
    throttledSeek();
  }
}
</script>
