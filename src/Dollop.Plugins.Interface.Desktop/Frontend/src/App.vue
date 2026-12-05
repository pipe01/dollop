<template>
  <TooltipProvider>
    <router-view />

    <teleport to="body">
      <toasts-view />
      <dialog-host />
    </teleport>
  </TooltipProvider>
</template>

<script setup lang="ts">
import { computed, ref, watchEffect } from "vue";
import { APCAcontrast, sRGBtoY } from "apca-w3";
import { useRouter } from "vue-router";
import { TooltipProvider } from "reka-ui";

import ToastsView from "./components/ToastsView.vue";
import DialogHost from "./components/DialogHost.vue";

declare global {
  interface Window {
    infiniframe: {
      host: {
        postData: (data: { id: string; command: "Post" | "Get"; data: any; version: 2 }) => void;
        receiveCallback: (cb: (msg: string) => void) => void;
      };
    };
  }
}

type RGB = [number, number, number];

const whiteY = sRGBtoY([255, 255, 255]);
const blackY = sRGBtoY([0, 0, 0]);

// TODO: prevent setting to a shade of green that is too similar to the one that shall not be named
const brandRGB = ref<RGB>([0xff, 0x6c, 0xa5]);
const foregroundHex = computed(() => {
  return Math.abs(APCAcontrast(whiteY, sRGBtoY(brandRGB.value)) as number) >=
    Math.abs(APCAcontrast(blackY, sRGBtoY(brandRGB.value)) as number)
    ? "white"
    : "black";
});

watchEffect(() => {
  document.documentElement.style.setProperty("--brand", `rgb(${brandRGB.value.join(",")})`);
  document.documentElement.style.setProperty("--brand-fg", foregroundHex.value);
});

const router = useRouter();
const previous = location.pathname != "/setup" ? location.pathname + location.search : undefined;

router.replace({
  name: "/setup",
  query: { redirect: previous },
});
</script>
