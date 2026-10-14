<template>
  <div>
    <h1>Album {{ album?.name }}</h1>
  </div>
</template>

<script setup lang="ts">
import { computed } from "vue";
import { useLibraryStore } from "@/state/library";

const props = defineProps<{
  id: string,
}>();

const library = useLibraryStore();

const album = computed(() => library.albums.get(props.id));
</script>
