<template>
  <ScrollingContainer v-if="artist" ref="root">
    <ArtistHeader :name="artist.name" :image="artist.images.full" :menu-target="{ kind: 'foundArtist', artist }">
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
              <ItemContextMenu v-if="item" :target="{ kind: 'foundAlbum', album: item }">
                <router-link :to="{ name: '/(dashboard)/find/album/[id]', params: { id: item.id } }">
                  <Card :name="item.title" :image="item.images" :icon="Bookmark">
                    <template #subtitle> {{ item.albumType }} • {{ item.releaseYear }} </template>
                    <template #button>
                      <TextTooltip :text="item.isMonitored ? 'Unmonitor album' : 'Monitor album'">
                        <BrandedButton @click="() => toggleMonitored(item)">
                          <BookmarkMinus v-if="item.isMonitored" class="text-black" />
                          <Bookmark v-else class="text-black" />
                        </BrandedButton>
                      </TextTooltip>
                    </template>
                    <template #addon v-if="item.isMonitored && !item.libraryId">
                      <TextTooltip
                        text="Monitored, not in Your Library"
                        class="absolute top-2 left-2 grid size-7 place-items-center rounded-full bg-black/60 ring-1 ring-white/20 backdrop-blur-sm"
                      >
                        <AlertTriangle pack="filled" class="text-yellow-500 size-4" />
                      </TextTooltip>
                    </template>
                    <template #addon v-else-if="item.isMonitored">
                      <TextTooltip
                        text="Monitored"
                        class="absolute top-2 left-2 grid size-7 place-items-center rounded-full bg-black/60 ring-1 ring-white/20 backdrop-blur-sm"
                      >
                        <Bookmark pack="filled" class="text-brand-500 size-4" />
                      </TextTooltip>
                    </template>
                  </Card>
                </router-link>
              </ItemContextMenu>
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
import { AlertTriangle, Bookmark, BookmarkMinus } from "@boxicons/vue";
import TextTooltip from "@/components/TextTooltip.vue";
import BrandedButton from "@/components/BrandedButton.vue";
import ItemContextMenu from "@/components/contextMenu/ItemContextMenu.vue";

definePage({
  meta: {
    requiresFinder: true,
  },
});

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
