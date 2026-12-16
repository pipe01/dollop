// Browser-only Vibrant setup, equivalent to `node-vibrant/browser`.
// We avoid the `node-vibrant` meta-package because it also pulls in
// `@vibrant/image-node` (jimp -> vulnerable file-type@16), which we never use.
import { BasicPipeline, Vibrant } from "@vibrant/core";
import { BrowserImage } from "@vibrant/image-browser";
import { MMCQ } from "@vibrant/quantizer-mmcq";
import { DefaultGenerator } from "@vibrant/generator-default";
import { readonly, ref, watch, type Ref } from "vue";
import { useEventListener } from "@vueuse/core";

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

export function hslToCSS(hsl: readonly [number, number, number], luminance?: number): string {
  return `hsl(${hsl[0] * 360} ${hsl[1] * 100}% ${(luminance ?? hsl[2]) * 100}%)`;
}

export function useVibrantColor(
  source: Ref<string | HTMLImageElement | null | undefined>,
  defaultColor = [0, 0, 0.2] as Color,
) {
  const color = ref<Color>(defaultColor);
  let generation = 0;

  async function update() {
    const gen = ++generation;
    const src = source.value;
    if (!src) return;

    let url: string;
    if (src instanceof HTMLImageElement) {
      // Not loaded yet (or failed), the load listener below will call us again
      if (!src.complete || !src.naturalWidth || !src.currentSrc) return;
      url = src.currentSrc;
    } else {
      url = src;
    }

    try {
      const palette = await Vibrant.from(url).getPalette();
      const hsl = [...(palette.Vibrant?.hsl ?? defaultColor)] as Color;

      hsl[2] = Math.max(0.15, Math.min(0.25, hsl[2])); // Clamp brightness

      // Make sure the source hasn't changed while we were awaiting
      if (gen === generation) {
        color.value = hsl;
      }
    } catch (err) {
      console.warn("Failed to extract color from image", url, err);
    }
  }

  watch(source, update, { immediate: true });
  useEventListener(
    () => (source.value instanceof HTMLImageElement ? source.value : null),
    "load",
    update,
  );

  return readonly(color);
}

export { Vibrant };
