<template>
  <div
    class="group relative flex h-4 items-center not-data-disabled:cursor-pointer data-disabled:cursor-not-allowed"
    @pointerdown="onPointerDown"
    @pointermove="onPointerMove"
    @pointerup="onPointerUp"
    @wheel="onWheel"
    @pointercancel="grabbingAt = null"
    @lostpointercapture="grabbingAt = null"
    :data-disabled="disabled ? 'disabled' : undefined"
  >
    <!-- Outer bar -->
    <div class="bg-track pointer-events-none h-1 w-full overflow-hidden rounded-full">
      <!-- Inner bar -->
      <div
        class="group-hover:bg-brand-600 h-full rounded-e-full bg-white"
        :style="{ width: clampedValue * 100 + '%' }"
      ></div>
    </div>

    <!-- Knob -->
    <div
      class="pointer-events-none invisible absolute top-1/2 size-3 -translate-1/2 rounded-full bg-white group-hover:visible"
      :style="{ left: clampedValue * 100 + '%' }"
      ref="knob"
    ></div>

    <!-- Tooltip -->
    <div
      ref="tooltip"
      class="bg-surface-raised pointer-events-none rounded-sm px-1.5 text-sm not-group-hover:invisible"
      :style="floatingStyles"
    >
      {{
        type == "percentage"
          ? Math.round(value * 100)
          : totalDuration !== undefined
            ? formatDurationShort(clampedValue * totalDuration)
            : ""
      }}
    </div>
  </div>
</template>

<script setup lang="ts">
import { formatDurationShort } from "@/utils";
import { autoUpdate, offset, useFloating } from "@floating-ui/vue";
import { computed, ref, useTemplateRef } from "vue";

const props = defineProps<{
  updateOnRelease?: boolean;
  type: "time" | "percentage";
  totalDuration?: number;
  allowScroll?: boolean;
  disabled?: boolean;
}>();

const knobEl = useTemplateRef("knob");
const tooltipEl = useTemplateRef("tooltip");

const { floatingStyles } = useFloating(knobEl, tooltipEl, {
  placement: "top",
  middleware: [offset(5)],
  whileElementsMounted: autoUpdate,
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
  if (!props.disabled && e.button === 0) {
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

function onWheel(e: WheelEvent) {
  if (props.allowScroll) {
    const increment = 0.05 * -Math.sign(e.deltaY);

    value.value = Math.min(1, Math.max(0, value.value + increment));
  }
}
</script>
