<template>
  <div class="bg-surface flex h-screen justify-center overflow-y-auto pt-10">
    <div class="animate-appear-down flex w-80 flex-col">
      <img src="/icon.svg" width="80" height="80" class="mb-5 self-center" />

      <h1 class="mb-5 text-center text-4xl font-bold tracking-tighter">Welcome back</h1>

      <ConnectionForm scope="library" @connected="onConnected" />
    </div>
  </div>
</template>

<script setup lang="ts">
import { useRouter } from "vue-router";

import ConnectionForm from "@/components/ConnectionForm.vue";
import { useAppStore } from "@/state/app";

const router = useRouter();
const app = useAppStore();
const redirect = router.currentRoute.value.query.redirect;

function onConnected() {
  app.hasFinder = true;
  router.replace(typeof redirect === "string" ? redirect : "/");
}
</script>
