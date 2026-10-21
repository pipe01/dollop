<template>
  <div class="p-2 hover:bg-white/10" :class="[!noIcon ? 'grid grid-cols-[2em_auto] items-center' : '']" @click="onClicked">
    <slot />
  </div>
</template>

<script setup lang="ts">
import { inject } from 'vue';
import { contextMenuKey } from './ContextMenu.vue';

defineProps<{
  noIcon?: boolean;
}>();

const emit = defineEmits<{
  (ev: "click"): void;
}>();

const contextMenuData = inject(contextMenuKey);

function onClicked() {
  contextMenuData?.close();

  emit("click");
}
</script>
