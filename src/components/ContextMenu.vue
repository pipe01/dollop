<template>
  <div class="contents" @contextmenu.prevent="openMenu">
    <slot name="default" />
  </div>

  <dialog ref="dialog" @close="openPosition = null" closedby="any" class="text-white backdrop:invisible">
    <div
      v-if="openPosition"
      ref="dropdown"
      class="contextmenu fixed z-10 min-w-70 rounded-sm bg-[#282828] p-1 text-sm"
      :style="{ left: openPosition[0] + 'px', top: openPosition[1] + 'px' }"
    >
      <slot name="menu" />
    </div>
  </dialog>
</template>

<script lang="ts">
export type ContextMenuData = {
  close: () => void;
};

export const contextMenuKey = Symbol() as InjectionKey<ContextMenuData>;
</script>

<script setup lang="ts">
import { InjectionKey, provide, ref, Teleport, useTemplateRef } from "vue";
import { onClickOutside } from "@vueuse/core";

const slots = defineSlots<{
  default(): any;
  menu(): any;
}>();

const dialogEl = useTemplateRef("dialog");
const openPosition = ref<[number, number] | null>(null);

function openMenu(e: PointerEvent) {
  openPosition.value = [e.screenX - 2, e.screenY - 2];
  dialogEl.value!.showModal();
}

const dropdownEl = useTemplateRef("dropdown");

// onClickOutside(dropdownEl, () => (openPosition.value = null));

provide(contextMenuKey, {
  close() {
    openPosition.value = null;
  },
});
</script>
