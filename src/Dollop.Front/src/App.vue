<template>
  <router-view />

  <teleport to="body">
    <toasts-view />
  </teleport>
</template>

<script setup lang="ts">
import { useRouter } from "vue-router";

import ToastsView from "./components/ToastsView.vue";
import { call } from "./rpc.ts";
import { onMounted } from "vue";

onMounted(() => call("JellyfinController", "LogIn", ["user", "password"]))

declare global {
  interface External {
    sendMessage: (msg: string) => void;
    receiveMessage: (cb: (msg: string) => void) => void;
  }
}

const router = useRouter();
const previous = location.pathname != "/" ? location.pathname + location.search : undefined;

router.replace({
  name: "setup",
  query: { redirect: previous },
});
</script>
