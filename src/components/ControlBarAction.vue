<template>
  <div
    class="relative transition-colors"
    :class="[
      enabled
        ? 'cursor-pointer not-active:hover:scale-105 active:scale-95 ' +
          (on ? 'text-cyan-600' : 'text-gray-400 not-active:hover:text-gray-200')
        : 'cursor-not-allowed text-gray-400/50',
    ]"
    @mouseup="onMouseUp"
  >
    <FontAwesomeIcon :icon="icon" />

    <div v-if="on" class="absolute bottom-0 left-1/2 -translate-x-1/2 text-xl leading-0 text-cyan-600">•</div>
  </div>
</template>

<script setup lang="ts">
import { FontAwesomeIcon, IconProp } from "@fortawesome/vue-fontawesome";

const props = defineProps<{
  icon: IconProp;
  enabled: boolean;
  canToggle?: boolean;
}>();

const on = defineModel<boolean>("on", { default: false });

function onMouseUp() {
  if (props.canToggle) {
    on.value = !on.value;
  }
}
</script>
