<template>
  <Container :id="route.params.id" :kind="ItemKind.Playlist" />
</template>

<script setup lang="ts">
import { useRoute } from "vue-router";
import { ItemKind } from "@/utils";
import Container from "@/components/Container.vue";

definePage({ name: "playlist" });

const route = useRoute("playlist");
</script>
