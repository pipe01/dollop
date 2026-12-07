<template>
  <ScrollingContainer v-if="artist" class="px-6 pt-16 pb-10" ref="root">
    <router-link :to="{ name: 'artist', params: { id: route.params.id } }">
      <h1 class="inline text-2xl font-bold hover:underline">{{ artist.name }}</h1>
    </router-link>

    <ScrollAreaVirtualizer
      :overscan="3"
      :options="rows"
      ref="virtualizer"
      v-slot="{ virtualItem: { index }, virtualizer }"
      :estimate-size="251"
    >
      <div
        class="grid justify-center"
        :style="{ gridTemplateColumns: `repeat(${columnCount}, minmax(150px, 196px))` }"
        :ref="(el) => virtualizer.measureElement(el as Element | null)"
      >
        <ItemCard v-for="item in rows[index]" :item="item" :is-loading="false" />
      </div>
    </ScrollAreaVirtualizer>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { useTemplateRef } from "vue";
import { useRoute } from "vue-router";
import { ScrollAreaVirtualizer } from "reka-ui";
import { useAsyncState } from "@vueuse/core";

import { LibraryController } from "@/rpc.generated";
import { useVirtualizedRows } from "@/utils";
import ItemCard from "@/components/items/ItemCard.vue";
import ScrollingContainer from "@/components/ScrollingContainer.vue";

definePage({ name: "artistAlbums" });

const route = useRoute("artistAlbums");

const { state: artist } = useAsyncState(() => LibraryController.getArtist(route.params.id), null);

const { rows, columnCount } = useVirtualizedRows(
  useTemplateRef("virtualizer"),
  (start, limit) => LibraryController.getArtistAlbums(route.params.id, start, limit),
  {
    containerElement: useTemplateRef("root"),
    maxColumns: 10,
    widthEstimate: 196,
  },
);
</script>
