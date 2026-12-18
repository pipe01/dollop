<template>
  <Container :id="route.params.id" :kind="LibraryItemKind.Album" :preselected-index="songIndex" />
</template>

<script setup lang="ts">
import { computed } from "vue";
import { useRoute } from "vue-router";

import Container from "@/components/Container.vue";
import { LibraryItemKind } from "@/rpc.generated";

definePage({ name: "album" });

const route = useRoute("album");
const songIndex = computed(() => typeof route.query.songIndex == "string" ? Number(route.query.songIndex) : undefined);
</script>
