<template>
  <router-view />

  <toasts-view />
</template>

<script setup lang="ts">
import { useRouter } from "vue-router";

import ToastsView from "./components/ToastsView.vue";

const router = useRouter();
const previous = location.pathname != "/" ? location.pathname : undefined;

router.replace({
  name: "setup",
  query: { redirect: previous },
});
</script>
