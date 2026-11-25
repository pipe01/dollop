<template>
  <div
    class="relative transition-colors"
    :class="[
      enabled
        ? 'cursor-pointer not-active:hover:scale-105 active:scale-95 ' +
          (on ? 'text-brand-600' : 'text-gray-400 not-active:hover:text-gray-200')
        : 'cursor-not-allowed text-gray-400/50',
    ]"
    @mouseup="onMouseUp"
  >
    <slot />

    <div v-if="on" class="text-brand-600 absolute bottom-0 left-1/2 -translate-x-1/2 text-xl leading-0">•</div>
  </div>
</template>

<script setup lang="ts">
const emit = defineEmits<{
  (ev: "click"): void;
}>();

const props = defineProps<{
  enabled: boolean;
  canToggle?: boolean;
}>();

const on = defineModel<boolean>("on", { default: false });

function onMouseUp() {
  if (props.canToggle) {
    on.value = !on.value;
  } else if (props.enabled) {
    emit("click");
  }
}
</script>
