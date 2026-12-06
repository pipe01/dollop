<template>
  <ScrollAreaRoot class="h-full overflow-hidden">
    <ScrollAreaViewport class="h-full me-2" v-bind="$attrs">
      <slot />
    </ScrollAreaViewport>
    <Scrollbar orientation="vertical" />
  </ScrollAreaRoot>
</template>

<script setup lang="ts">
import { ScrollAreaRoot, ScrollAreaViewport } from "reka-ui";
import Scrollbar from "./Scrollbar.vue";

defineOptions({ inheritAttrs: false });
</script>
