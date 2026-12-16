<template>
  <!--
    crossorigin is needed so the loaded image can be read back from a canvas (see vibrant.ts).
    Every <img> showing library images should set it, otherwise the browser may reuse a cached
    non-CORS response for a CORS request and fail to load the image.
  -->
  <img
    v-if="!failed && src"
    ref="img"
    v-bind="$attrs"
    class="bg-surface-raised object-cover"
    crossorigin="anonymous"
    :src="src"
    :width="width"
    :height="height"
    @error="failed = true"
    :style="{ width: width + 'px', height: height + 'px' }"
    loading="lazy"
  />
  <div
    v-else
    v-bind="$attrs"
    class="bg-surface-raised grid items-center justify-center"
    :style="{ width: width + 'px', height: height + 'px' }"
  >
    <Music class="opacity-50" :width="width ? width * iconSize : 64" :height="height ? height * iconSize : 64" />
  </div>
</template>

<script setup lang="ts">
import { ref, useTemplateRef } from "vue";
import { Music } from "@boxicons/vue";

const { iconSize = 0.5 } = defineProps<{
  src: string | null | undefined;
  width?: number;
  height?: number;
  iconSize?: number;
}>();

const failed = ref(false);

const img = useTemplateRef<HTMLImageElement>("img");

defineExpose({
  /** The rendered <img>, or null while showing the fallback icon. */
  img,
});
</script>
