<template>
  <ScrollAreaRoot class="h-full overflow-hidden outline-none">
    <ScrollAreaViewport class="me-2 h-full outline-none" v-bind="$attrs">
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
