<template>
  <ScrollingContainer v-if="artist" class="px-6 pt-16 pb-10" ref="root">
    <router-link :to="{ name: 'artist', params: { id: route.params.id } }">
      <h1 class="inline text-2xl font-bold hover:underline">{{ artist.name }}</h1>
    </router-link>

    <ScrollAreaVirtualizer
      :overscan="3"
      :options="albumRows"
      ref="virtualizer"
      v-slot="{ virtualItem: { index }, virtualizer }"
      :estimate-size="251"
    >
      <div
        class="grid justify-center"
        :style="{ gridTemplateColumns: `repeat(${columnCount}, minmax(150px, 196px))` }"
        :ref="(el) => virtualizer.measureElement(el as Element | null)"
      >
        <ItemCard v-for="item in albumRows[index]" :item="item" :is-loading="false" />
      </div>
    </ScrollAreaVirtualizer>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { computed, useTemplateRef } from "vue";
import { useRoute } from "vue-router";
import type { ComponentExposed } from "vue-component-type-helpers";
import { ScrollAreaVirtualizer } from "reka-ui";
import { useAsyncState, useElementSize } from "@vueuse/core";
import { chunk } from "lodash";

import { LibraryController, type Album } from "@/rpc.generated";
import { useVirtualizedPages } from "@/utils";
import ItemCard from "@/components/items/ItemCard.vue";
import ScrollingContainer from "@/components/ScrollingContainer.vue";

definePage({ name: "artistAlbums" });

const route = useRoute("artistAlbums");

const { state: artist } = useAsyncState(() => LibraryController.getArtist(route.params.id), null);

const virtualizerEl = useTemplateRef<ComponentExposed<typeof ScrollAreaVirtualizer>>("virtualizer");
const virtualizerSize = useElementSize(useTemplateRef("root"));

const idealCardWidth = 196;
const columnCount = computed(() => Math.max(1, Math.min(10, Math.ceil(virtualizerSize.width.value / idealCardWidth))));

const { items: albums } = useVirtualizedPages<Album>(
  () => virtualizerEl.value?.virtualizer,
  (start, limit) => LibraryController.getArtistAlbums(route.params.id, start, limit),
  { pageSize: 25, divider: columnCount },
);

const albumRows = computed(() => chunk(albums.value, columnCount.value));
</script>
