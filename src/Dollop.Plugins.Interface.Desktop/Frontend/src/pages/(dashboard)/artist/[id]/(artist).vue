<template>
  <div v-if="!isLoading && !artist" class="flex h-full flex-col items-center justify-center">
    <AlertCircle size="xl" />
    <h1 class="mt-6 text-3xl font-bold">Couldn't find that artist</h1>
    <h2 class="mt-2">Search for something else?</h2>
  </div>
  <ScrollingContainer v-else-if="artist" class="w-full" ref="container">
    <header
      class="bg-brand-800 flex h-4/10 min-h-60 w-full flex-col items-center bg-cover bg-center px-5"
      :style="{
        backgroundImage: `linear-gradient(to top, rgba(0,0,0,.6), transparent 60%), url(${primaryImage.blobUrl})`,
      }"
    >
      <ItemContextMenu :target="{ kind: 'artist', artist }">
        <div class="mt-auto w-full max-w-[1920px]">
          <!-- The h1 needs to be inside an element because of fitty -->
          <h1 class="font-extrabold" ref="nameBig">{{ artist.name }}</h1>
        </div>
      </ItemContextMenu>
    </header>

    <div
      class="to-surface flex min-h-0 flex-col items-center bg-linear-to-b bg-size-[auto_11em] bg-no-repeat p-5 pb-30"
      :style="{ '--tw-gradient-from': hslToCSS(primaryImage.color, 0.2) }"
    >
      <div class="min-h-0 w-full max-w-[1920px]" ref="contentContainer">
        <div class="mb-6 flex items-stretch gap-5">
          <BrandedPlayButton big />

          <ItemContextMenu :target="{ kind: 'artist', artist }" open-on-click>
            <button class="cursor-pointer text-white/70 hover:text-white" aria-label="Show options">
              <DotsHorizontalRounded size="md" />
            </button>
          </ItemContextMenu>
        </div>

        <section class="mb-10 max-w-7/12" v-if="!featuredSongs || featuredSongs.length > 0">
          <h2 class="mb-3 text-2xl font-bold">Most played</h2>

          <template v-if="featuredSongs">
            <div>
              <ItemContextMenu
                v-for="(item, index) in featuredSongs.slice(0, isFeaturedExpanded ? undefined : 5)"
                :key="item.song.id"
                :target="targetFor(item.song)"
              >
                <ContainerListItem
                  :song="item.song"
                  :index="index"
                  :play-count="item.playCount"
                  show-album-cover
                  @play="() => playSong(item.song)"
                />
              </ItemContextMenu>
            </div>

            <button
              v-if="featuredSongs && featuredSongs.length > 5"
              class="p-4 text-sm font-bold text-white/75 hover:text-white"
              @click="isFeaturedExpanded = !isFeaturedExpanded"
            >
              Show {{ isFeaturedExpanded ? "less" : "more" }}
            </button>
          </template>
          <template v-else>
            <div v-for="i in 5">
              <ContainerListItem :song="undefined" :index="i - 1" />
            </div>
          </template>
        </section>

        <section>
          <div class="mb-3 flex items-end">
            <h2 class="text-2xl font-bold">Discography</h2>

            <router-link
              v-if="shownAlbums.length < (albums?.total ?? 0)"
              :to="{ name: 'artistAlbums', params: { id: artist.id } }"
              class="ms-auto text-sm font-bold text-white/75 hover:underline"
            >
              Show all
            </router-link>
          </div>

          <div
            class="-mx-3 grid"
            :style="{ gridTemplateColumns: `repeat(${shownAlbums.length}, minmax(150px, 196px))` }"
          >
            <ItemCard v-for="album in shownAlbums" :item="album" :is-loading="albums == null" />
          </div>
        </section>
      </div>
    </div>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, ref, useTemplateRef, watch } from "vue";
import { AlertCircle, DotsHorizontalRounded } from "@boxicons/vue";
import { useAsyncState, useElementSize, useResizeObserver } from "@vueuse/core";
import { useRoute } from "vue-router";
import fitty, { type FittyInstance } from "fitty";

import { LibraryController, PlayerController, type Song } from "@/rpc.generated";
import { hslToCSS, useVibrantColor } from "@/vibrant";
import ContainerListItem from "@/components/items/ContainerListItem.vue";
import BrandedPlayButton from "@/components/BrandedPlayButton.vue";
import { useEmitterOn } from "@/events";
import ItemContextMenu from "@/components/contextMenu/ItemContextMenu.vue";
import { targetFor } from "@/components/contextMenu/entries";
import ItemCard from "@/components/items/ItemCard.vue";
import ScrollingContainer from "@/components/ScrollingContainer.vue";

definePage({ name: "artist" });

const route = useRoute("artist");

const isFeaturedExpanded = ref(false);

const {
  state: artist,
  isLoading,
  execute: reloadArtist,
} = useAsyncState(() => LibraryController.getArtist(route.params.id), null);

const { state: featuredSongs, execute: reloadFeatured } = useAsyncState(
  () => LibraryController.getMostPlayedArtistSongs(route.params.id, 10),
  null,
);
const { state: albums, execute: reloadAlbums } = useAsyncState(
  () => LibraryController.getArtistAlbums(route.params.id, 0, maxAlbums),
  null,
);
useEmitterOn("reload", () => {
  reloadArtist();
  reloadFeatured();
  reloadAlbums();
});

const primaryImage = useVibrantColor(computed(() => artist.value?.primaryImage.full));

const containerEl = useTemplateRef("container");
const nameBigEl = useTemplateRef("nameBig");
let fitter: FittyInstance | null = null;
watch(nameBigEl, (el) => {
  if (el) {
    fitter = fitty(el, {
      maxSize: 96,
      multiLine: false,
    });
  }
});
onBeforeUnmount(() => fitter?.unsubscribe());
useResizeObserver(containerEl, () => fitter?.fit());

const maxAlbums = 10;

const contentContainerSize = useElementSize(useTemplateRef("contentContainer"));

const albumCardWidthPx = 196;
const shownAlbums = computed(() => {
  const items = albums.value?.page ?? Array.from({ length: maxAlbums });

  const count = Math.min(items.length, Math.ceil(contentContainerSize.width.value / albumCardWidthPx));
  return items.slice(0, count);
});

function playSong(song: Song) {
  PlayerController.playSong(song.albumID, song.indexInAlbum);
}
</script>
