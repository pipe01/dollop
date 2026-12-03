<template>
  <Container :id="route.params.id" :kind="LibraryItemKind.Playlist" />
</template>

<script setup lang="ts">
import { useRoute } from "vue-router";
import Container from "@/components/Container.vue";
import { LibraryItemKind } from "@/rpc.generated";

definePage({ name: "playlist" });

const route = useRoute("playlist");
</script>
