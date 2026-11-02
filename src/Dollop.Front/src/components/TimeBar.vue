<template>
  <div class="flex items-center" :class="{ 'pointer-events-none': !enabled }">
    <span class="w-10 text-end text-xs text-[#b3b3b3]">{{ enabled ? formatDurationShort(position!) : "--:--" }}</span>

    <Slider
      :model-value="enabled ? props.position! / props.duration! : 0"
      @update:model-value="throttledSeek"
      class="mx-2 grow"
      update-on-release
      type="time"
      :total-duration="duration ?? 0"
      :disabled="!canSeek"
    />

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
import throttle from "lodash/throttle";

import { formatDurationShort } from "@/utils";
import Slider from "./Slider.vue";

const emit = defineEmits<{
  (ev: "seek", position: number): void;
}>();

const props = defineProps<{
  canSeek: boolean;
  duration?: number;
  position?: number;
}>();

const enabled = computed(() => props.position != null && props.duration != null);

const timeLeftMode = ref(false);

const throttledSeek = throttle((pos: number) => emit("seek", pos * props.duration!), 0);
</script>
