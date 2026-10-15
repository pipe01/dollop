<template>
  <div ref="reference" v-bind="$attrs" @click="show = !show">
    <slot name="trigger" />
  </div>
  <div
    v-if="show"
    ref="floating"
    :style="floatingStyles"
    class="z-10 mt-3 min-w-70 rounded-sm bg-[#282828] p-1 text-sm"
  >
    <slot name="content" />
  </div>
</template>

<script setup lang="ts">
import { ref, useTemplateRef } from "vue";
import { shift, useFloating } from "@floating-ui/vue";
import { onClickOutside } from "@vueuse/core";

const show = ref(false);

const reference = useTemplateRef("reference");
const floating = useTemplateRef("floating");
const { floatingStyles } = useFloating(reference, floating, {
  placement: "bottom-start",
  middleware: [
    shift({
      padding: 10,
    }),
  ],
  strategy: "fixed",
  open: show,
});

onClickOutside(floating, () => (show.value = false));
</script>
