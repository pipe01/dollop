<template>
  <ScrollingContainer v-if="album">
    <ContainerHeader :image="album.images.full ?? album.images.thumbnail">
      <template #title>{{ album.title }}</template>
      <template #subtitle></template>

      <div class="h-100"></div>
    </ContainerHeader>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { useRoute } from 'vue-router';
import { useAsyncState } from '@vueuse/core';

import ContainerHeader from '@/components/headers/ContainerHeader.vue';
import ScrollingContainer from '@/components/ScrollingContainer.vue';
import { FinderController } from '@/rpc.generated';
import { useEmitterOn } from '@/events';
import { watch } from 'vue';

definePage({
  meta: {
    requiresFinder: true,
  },
});

const route = useRoute("/(dashboard)/find/album/[id]");

const { state: album, execute: reloadAlbum } = useAsyncState(() => FinderController.getAlbum(route.params.id), null);
watch(album, a => console.log(a?.images.full))

useEmitterOn("reload", () => {
  reloadAlbum();
})
</script>
