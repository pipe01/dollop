<template>
  <ContextMenuRoot v-model:open="open">
    <ContextMenuTrigger as-child :disabled="disabled || !target" @click.stop="onClick" v-bind="$attrs">
      <slot />
    </ContextMenuTrigger>

    <ContextMenuPortal>
      <MenuContent>
        <MenuEntries :entries="entries" />
      </MenuContent>
    </ContextMenuPortal>
  </ContextMenuRoot>
</template>

<script setup lang="ts">
import { shallowRef, watch } from "vue";
import { ContextMenuPortal, ContextMenuRoot, ContextMenuTrigger } from "reka-ui";

import MenuContent from "./primitives/MenuContent.vue";
import MenuEntries from "./MenuEntries.vue";
import { entriesFor } from "./entries";
import type { MenuEntry, MenuTarget } from "./types";

const open = defineModel("open", { default: false });

const props = defineProps<{
  target: MenuTarget | null | undefined | (() => MenuTarget | null | undefined);
  disabled?: boolean;
  openOnClick?: boolean;
}>();

const entries = shallowRef<MenuEntry[]>([]);

watch(open, (open) => {
  if (!open) return;

  const target = typeof props.target === "function" ? props.target() : props.target;
  entries.value = target ? entriesFor(target) : [];
});

function onClick(e: MouseEvent) {
  if (!props.openOnClick) return;

  const el = e.currentTarget! as HTMLElement;
  const box = el.getBoundingClientRect();

  e.currentTarget!.dispatchEvent(
    new MouseEvent("contextmenu", { bubbles: true, clientX: box.left, clientY: box.bottom }),
  );
}
</script>
