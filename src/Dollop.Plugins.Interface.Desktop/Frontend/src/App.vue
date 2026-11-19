<template>
  <router-view />

  <teleport to="body">
    <toasts-view />
  </teleport>
</template>

<script setup lang="ts">
import { useRouter } from "vue-router";

import ToastsView from "./components/ToastsView.vue";

declare global {
  interface Window {
    infiniframe: {
      host: {
        postData: (data: { id: string, command: "Post" | "Get", data: any, version: 2 }) => void,
        receiveCallback: (cb: (msg: string) => void) => void,
      }
    }
  }
}

const router = useRouter();
const previous = location.pathname != "/" ? location.pathname + location.search : undefined;

router.replace({
  name: "setup",
  query: { redirect: previous },
});
</script>
