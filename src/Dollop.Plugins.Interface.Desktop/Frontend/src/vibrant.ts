// Browser-only Vibrant setup, equivalent to `node-vibrant/browser`.
// We avoid the `node-vibrant` meta-package because it also pulls in
// `@vibrant/image-node` (jimp -> vulnerable file-type@16), which we never use.
import { BasicPipeline, Vibrant } from "@vibrant/core";
import { BrowserImage } from "@vibrant/image-browser";
import { MMCQ } from "@vibrant/quantizer-mmcq";
import { DefaultGenerator } from "@vibrant/generator-default";

const pipeline = new BasicPipeline().filter
  .register("default", (r, g, b, a) => a >= 125 && !(r > 250 && g > 250 && b > 250))
  .quantizer.register("mmcq", MMCQ)
  .generator.register("default", DefaultGenerator);

Vibrant.use(pipeline);
Vibrant.DefaultOpts.ImageClass = BrowserImage;
Vibrant.DefaultOpts.quantizer = "mmcq";
Vibrant.DefaultOpts.generators = ["default"];
Vibrant.DefaultOpts.filters = ["default"];

export { Vibrant };
