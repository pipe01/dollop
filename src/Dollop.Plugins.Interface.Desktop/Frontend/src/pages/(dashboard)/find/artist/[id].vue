<template>
  <ScrollingContainer v-if="artist" ref="root">
    <ArtistHeader :name="artist.name" :image="artist.images.full" :menu-target="{ kind: 'foundItem', item: artist }">
      <div class="mt-5" />

      <DownloadingList :artist-id="artist.id" />

      <section class="mt-5 min-h-0">
        <SectionHeader title="Albums" />

        <ScrollAreaVirtualizer
          ref="virtualizer"
          :options="rows"
          v-slot="{ virtualItem: { index }, virtualizer }"
          :estimate-size="251"
          :overscan="3"
        >
          <div
            class="grid justify-center"
            :style="{ gridTemplateColumns: `repeat(${columnCount}, minmax(150px, 196px))` }"
            :ref="(el) => virtualizer.measureElement(el as Element | null)"
          >
            <template v-for="item in rows[index]">
              <Card v-if="item" :name="item.title" :image="item.images" :icon="Bookmark">
                <template #subtitle> {{ item.albumType }} • {{ item.releaseYear }} </template>
                <template #button>
                  <TextTooltip :text="item.isMonitored ? 'Unmonitor album' : 'Monitor album'">
                    <BrandedButton @click="() => toggleMonitored(item)">
                      <BookmarkMinus v-if="item.isMonitored" class="text-black" />
                      <BookmarkPlus v-else class="text-black" />
                    </BrandedButton>
                  </TextTooltip>
                </template>
                <template #addon v-if="item.isMonitored">
                  <Bookmark
                    pack="filled"
                    class="text-brand-500 absolute right-2 bottom-2 cursor-pointer rounded-full shadow-xl"
                  />
                </template>
              </Card>
              <CardPlaceholder v-else />
            </template>
          </div>
        </ScrollAreaVirtualizer>
      </section>
    </ArtistHeader>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { useRoute } from "vue-router";
import { useAsyncState } from "@vueuse/core";

import { FinderController, type FoundAlbum } from "@/rpc.generated";
import ArtistHeader from "@/components/headers/ArtistHeader.vue";
import DownloadingList from "@/components/DownloadingList.vue";
import ScrollingContainer from "@/components/ScrollingContainer.vue";
import SectionHeader from "@/components/SectionHeader.vue";
import { ScrollAreaVirtualizer } from "reka-ui";
import { useVirtualizedRows } from "@/utils";
import { useTemplateRef } from "vue";
import Card from "@/components/items/Card.vue";
import CardPlaceholder from "@/components/items/CardPlaceholder.vue";
import { useEmitterOn } from "@/events";
import { Bookmark, BookmarkMinus, BookmarkPlus } from "@boxicons/vue";
import TextTooltip from "@/components/TextTooltip.vue";
import BrandedButton from "@/components/BrandedButton.vue";

const route = useRoute("/(dashboard)/find/artist/[id]");

const { state: artist, execute: reloadArtist } = useAsyncState(() => FinderController.getArtist(route.params.id), null);

const {
  rows,
  columnCount,
  reset: reloadAlbums,
} = useVirtualizedRows(
  useTemplateRef("virtualizer"),
  (start, limit) => FinderController.getArtistAlbums(route.params.id, start, limit),
  {
    containerElement: useTemplateRef("root"),
    maxColumns: 10,
    widthEstimate: 196,
  },
);

useEmitterOn("reload", () => {
  reloadArtist();
  reloadAlbums();
});

async function toggleMonitored(album: FoundAlbum) {
  await FinderController.setAlbumsMonitored([album.id], !album.isMonitored);
  album.isMonitored = !album.isMonitored;
}
</script>
