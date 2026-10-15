<template>
  <router-view />

  <toasts-view />
</template>

<script setup lang="ts">
import { useRouter } from "vue-router";

import ToastsView from "./components/ToastsView.vue";

useRouter().replace("/");
</script>
