<template>
  <template v-for="(entry, i) in entries" :key="i">
    <MenuSeparator v-if="entry.type === 'separator'" />

    <MenuItem v-else-if="entry.type === 'item'" :icon="entry.icon" :danger="entry.danger" @select="run(entry)">
      {{ entry.label }}
    </MenuItem>

    <ContextMenuSub v-else-if="entry.type === 'sub'">
      <MenuSubTrigger :icon="entry.icon">{{ entry.label }}</MenuSubTrigger>
      <ContextMenuPortal>
        <MenuSubContent>
          <MenuEntries :entries="entry.children.filter((e) => !!e)" />
        </MenuSubContent>
      </ContextMenuPortal>
    </ContextMenuSub>

    <component v-else :is="entry.component" v-bind="entry.props" />
  </template>
</template>

<script setup lang="ts">
import { ContextMenuPortal, ContextMenuSub } from "reka-ui";

import MenuItem from "./primitives/MenuItem.vue";
import MenuSeparator from "./primitives/MenuSeparator.vue";
import MenuSubContent from "./primitives/MenuSubContent.vue";
import MenuSubTrigger from "./primitives/MenuSubTrigger.vue";
import type { MenuEntry } from "./types";
import { toast } from "@/utils";

defineProps<{
  entries: MenuEntry[];
}>();

async function run(entry: Extract<MenuEntry, { type: "item" }>) {
  try {
    await entry.run();
  } catch (e) {
    console.error(e);
    toast(`Couldn't ${entry.label.toLocaleLowerCase()}`, "error");
  }
}
</script>
