<template>
  <Container :id="route.params.id" :kind="ItemKind.Album" />
</template>

<script setup lang="ts">
import { useRoute } from "vue-router";
import { ItemKind } from "@/utils";
import Container from "@/components/Container.vue";

definePage({ name: "album" });

const route = useRoute("album");
</script>
