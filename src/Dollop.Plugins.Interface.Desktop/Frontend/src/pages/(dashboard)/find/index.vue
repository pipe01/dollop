<template>
  <ScrollingContainer class="pb-10">
    <h1 class="my-8 text-center text-4xl font-bold">Set up a Finder</h1>

    <div class="flex flex-col items-center">
      <ConnectionForm scope="finder" class="w-80" @connected="onConnected" />
    </div>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { useRoute, useRouter } from "vue-router";

import ConnectionForm from "@/components/ConnectionForm.vue";
import ScrollingContainer from "@/components/ScrollingContainer.vue";
import { useFinderStore } from "@/state/finder";
import { FinderController } from "@/rpc.generated";

definePage({
  meta: {
    hideLeftDashboardPanel: true,
  },
});

const route = useRoute("/(dashboard)/find/");

const router = useRouter();
const finder = useFinderStore();

async function onConnected() {
  const details = await FinderController.getDetails();

  finder.details = details;
  router.replace(typeof route.query.redirect == "string" ? route.query.redirect : "/find/home");
}
</script>
