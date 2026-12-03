<template>
  <ScrollAreaRoot v-if="artist" class="h-full overflow-hidden" :scroll-hide-delay="800" ref="root">
    <ScrollAreaViewport class="h-full px-6 pt-16 pb-10">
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
    </ScrollAreaViewport>
    <Scrollbar orientation="vertical" />
  </ScrollAreaRoot>
</template>

<script setup lang="ts">
import { computed, useTemplateRef } from "vue";
import { useRoute } from "vue-router";
import type { ComponentExposed } from "vue-component-type-helpers";
import { ScrollAreaRoot, ScrollAreaViewport, ScrollAreaVirtualizer } from "reka-ui";
import { useAsyncState, useElementSize } from "@vueuse/core";
import { chunk } from "lodash";

import Scrollbar from "@/components/Scrollbar.vue";
import { LibraryController, type Album } from "@/rpc.generated";
import { useVirtualizedPages } from "@/utils";
import ItemCard from "@/components/items/ItemCard.vue";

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
