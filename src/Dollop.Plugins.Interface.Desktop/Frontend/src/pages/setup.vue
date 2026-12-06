<template>
  <div class="bg-surface flex h-screen justify-center overflow-y-auto pt-10">
    <div v-if="isCheckingStored">
      <h1>Connecting to server</h1>
    </div>
    <div v-else class="animate-appear-down flex w-80 flex-col">
      <img src="/icon.svg" width="80" height="80" class="mb-5 self-center" />

      <h1 class="mb-5 text-center text-4xl font-bold tracking-tighter">Welcome back</h1>

      <ConnectionForm scope="library" @connected="router.replace('/')" />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { useRouter } from "vue-router";

import { emitter } from "@/events.ts";
import { ConnectionController } from "@/rpc.generated.ts";
import ConnectionForm from "@/components/ConnectionForm.vue";

const router = useRouter();
const redirect = router.currentRoute.value.query.redirect;

const isCheckingStored = ref(true);

ConnectionController.checkSavedAuth("library")
  .then((baseUrl) => {
    if (baseUrl) {
      router.replace(typeof redirect === "string" ? redirect : "/");
    } else {
      isCheckingStored.value = false;
    }
  })
  .catch((e) => {
    emitter.emit("toast", {
      message: "Failed to connect using stored credentials: " + e,
      severity: "error",
      duration: 10000,
    });
    isCheckingStored.value = false;
  });
</script>
