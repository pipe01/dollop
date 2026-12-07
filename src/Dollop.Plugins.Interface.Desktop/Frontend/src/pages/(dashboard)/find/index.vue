<template>
  <ScrollingContainer class="pb-10">
    <h1 class="my-8 text-center text-4xl font-bold">Set up a Finder</h1>

    <div class="flex flex-col items-center">
      <ConnectionForm scope="finder" class="w-80" @connected="onConnected" />
    </div>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { useRouter } from "vue-router";

import ConnectionForm from "@/components/ConnectionForm.vue";
import ScrollingContainer from "@/components/ScrollingContainer.vue";
import { useFinderStore } from "@/state/finder";

definePage({
  meta: {
    hideLeftDashboardPanel: true,
  },
});

const router = useRouter();
const finder = useFinderStore();

function onConnected() {
  finder.isConnected = true;
  router.replace("/find/home");
}
</script>
