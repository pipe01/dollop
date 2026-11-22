<template>
  <span>
    <template v-for="(artist, index) in artists">
      <span v-if="index > 0">, </span>
      <router-link :to="{ name: 'artist', params: { id: artist.id } }" class="hover:underline">
        {{ artist.name }}
      </router-link>
    </template>
  </span>
</template>

<script setup lang="ts">
import type { ShortArtist } from "@/rpc.generated";

defineProps<{
  artists: ShortArtist[];
}>();
</script>
