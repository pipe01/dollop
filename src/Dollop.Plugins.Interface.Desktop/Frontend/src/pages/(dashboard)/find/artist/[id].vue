<template>
  <ScrollingContainer v-if="artist">
    <ArtistHeader
      :name="artist.name"
      :image="artist.images.full"
      :menu-target="{ kind: 'foundItem', item: artist }"
    >
      <div class="mt-5" />
      <DownloadingList :artist-id="artist.id" />
      <div class="h-50"></div>
    </ArtistHeader>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { useRoute } from "vue-router";

import { FinderController } from "@/rpc.generated";
import { useAsyncState } from "@vueuse/core";
import ArtistHeader from "@/components/headers/ArtistHeader.vue";
import DownloadingList from "@/components/DownloadingList.vue";

const route = useRoute("/(dashboard)/find/artist/[id]");

const { state: artist } = useAsyncState(() => FinderController.getArtist(route.params.id), null);
</script>
