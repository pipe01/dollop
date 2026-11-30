// Browser-only Vibrant setup, equivalent to `node-vibrant/browser`.
// We avoid the `node-vibrant` meta-package because it also pulls in
// `@vibrant/image-node` (jimp -> vulnerable file-type@16), which we never use.
import { BasicPipeline, Vibrant } from "@vibrant/core";
import { BrowserImage } from "@vibrant/image-browser";
import { MMCQ } from "@vibrant/quantizer-mmcq";
import { DefaultGenerator } from "@vibrant/generator-default";
import { computed, onUnmounted, ref, watch, type Ref } from "vue";

const pipeline = new BasicPipeline().filter
  .register("default", (r, g, b, a) => a >= 125 && !(r > 250 && g > 250 && b > 250))
  .quantizer.register("mmcq", MMCQ)
  .generator.register("default", DefaultGenerator);

Vibrant.use(pipeline);
Vibrant.DefaultOpts.ImageClass = BrowserImage;
Vibrant.DefaultOpts.quantizer = "mmcq";
Vibrant.DefaultOpts.generators = ["default"];
Vibrant.DefaultOpts.filters = ["default"];

export type Color = [number, number, number];

export function hslToCSS(hsl: [number, number, number], luminance?: number): string {
  return `hsl(${hsl[0] * 360} ${hsl[1] * 100}% ${(luminance ?? hsl[2]) * 100}%)`;
}

export function useVibrantColor(imageUrl: Ref<string | null | undefined>, defaultColor = [0, 0, 0.2] as Color) {
  const color = ref<Color>(defaultColor);
  const blobUrl = ref<string>();

  watch(
    imageUrl,
    async (url) => {
      if (blobUrl.value) URL.revokeObjectURL(blobUrl.value);
      blobUrl.value = undefined;

      if (!url) return;

      const resp = await fetch(url);
      const blob = await resp.blob();

      const dataUrl = URL.createObjectURL(blob);

      const palette = await Vibrant.from(dataUrl).getPalette();
      const hsl = palette.Vibrant?.hsl ?? defaultColor;

      hsl[2] = Math.max(0.15, Math.min(0.25, hsl[2])); // Clamp brightness

      // Make sure it hasn't changed while we were awaiting
      if (imageUrl.value == url) {
        blobUrl.value = dataUrl;
        color.value = hsl;
      }
    },
    { immediate: true },
  );
  onUnmounted(() => {
    if (blobUrl.value) URL.revokeObjectURL(blobUrl.value);
  });

  return computed(() => ({ color: color.value, blobUrl: blobUrl.value }));
}

export { Vibrant };
