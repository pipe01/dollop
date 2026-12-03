<template>
  <div v-if="artist" class="px-6 pt-16">
    <router-link :to="{ name: 'artist', params: { id: route.params.id } }">
      <h1 class="inline text-2xl font-bold hover:underline">{{ artist.name }}</h1>
    </router-link>

    <div></div>
  </div>
</template>

<script setup lang="ts">
import { LibraryController } from "@/rpc.generated";
import { useAsyncState } from "@vueuse/core";
import { useRoute } from "vue-router";

definePage({ name: "artistAlbums" });

const route = useRoute("artistAlbums");

const { state: artist } = useAsyncState(() => LibraryController.getArtist(route.params.id), null);
</script>
