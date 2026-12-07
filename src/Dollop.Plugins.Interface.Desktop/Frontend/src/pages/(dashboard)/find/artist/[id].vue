<template>
  <ScrollingContainer v-if="artist">
    <ArtistHeader
      :name="artist.name"
      :image="artist.images.full"
      :menu-target="{ kind: 'foundItem', item: artist }"
    >
      <div class="h-50"></div>
    </ArtistHeader>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { useRoute } from "vue-router";

import { FinderController } from "@/rpc.generated";
import { useAsyncState } from "@vueuse/core";
import ArtistHeader from "@/components/headers/ArtistHeader.vue";

const route = useRoute("/(dashboard)/find/artist/[id]");

const { state: artist } = useAsyncState(() => FinderController.getArtist(route.params.id), null);
</script>
