<template>
  <ScrollingContainer class="pb-10">
    <h1 class="my-8 text-center text-4xl font-bold">Set up a Finder</h1>

    <div class="flex flex-col items-center">
      <ConnectionForm scope="finder" class="w-80" />
    </div>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import ConnectionForm from "@/components/ConnectionForm.vue";
import ScrollingContainer from "@/components/ScrollingContainer.vue";

definePage({
  meta: {
    hideLeftDashboardPanel: true,
  },
});
</script>
