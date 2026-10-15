<template>
  <router-view />
</template>

<script setup lang="ts">
import { useRouter } from "vue-router";

useRouter().replace("/");
</script>
