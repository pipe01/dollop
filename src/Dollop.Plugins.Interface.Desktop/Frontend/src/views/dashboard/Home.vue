<template>
  <div class="flex min-w-0 flex-col gap-4 py-6">
    <section v-for="(section, sectionIndex) in sections" :key="section.id" class="w-full max-w-full min-w-0">
      <h2 class="mb-3 ps-8 text-2xl font-bold">{{ section.title }}</h2>

      <div class="w-full min-w-0 scrollbar-none overflow-x-auto">
        <PlaceholderList
          class="w-max px-5"
          :item-size="192"
          :items="sectionItems[sectionIndex] ?? []"
          orientation="horizontal"
          :placeholder-count="sectionItems[sectionIndex] ? 0 : itemsPerRow"
        >
          <template #item="{ item }">
            <component
              :is="item ? RouterLink : 'div'"
              class="group relative block w-48 min-w-0 rounded-lg p-3"
              :class="{ 'cursor-pointer': item }"
              :to="item ? linkToItem(item) : ''"
            >
              <template v-if="item">
                <!-- Background hover highlight -->
                <div
                  class="absolute inset-3 rounded-lg transition-[background-color,inset] duration-200 ease-[cubic-bezier(0.3,0,0,1)] group-hover:inset-0 group-hover:group-not-active:bg-white/5 group-active:bg-black"
                />

                <div class="relative flex flex-col">
                  <div class="relative mb-3">
                    <FallbackImage :src="item.primaryImage.full" :width="170" :height="170" class="rounded-md" />

                    <div
                      class="absolute right-2 bottom-0 transition-[opacity,bottom] duration-300 not-group-hover:opacity-0 group-hover:bottom-2"
                    >
                      <button
                        class="bg-brand-500 hover:not-active:bg-brand-400 active:bg-brand-600 cursor-pointer rounded-full p-2.5 shadow-lg/70 transition-[background-color,transform] duration-100 hover:not-active:scale-103"
                        @click.prevent="playItem(item)"
                      >
                        <Play pack="filled" class="text-black" />
                      </button>
                    </div>
                  </div>

                  <span class="truncate font-medium">{{ item.title }}</span>
                  <span class="truncate text-sm text-white/75">
                    {{ isAlbum(item) || isSong(item) ? item.artists[0] : "Playlist" }}
                  </span>
                </div>
              </template>
              <template v-else>
                <div class="mb-3 size-42.5 animate-pulse rounded-md bg-white/30" />

                <div class="mb-1 h-4 w-28 animate-pulse rounded-sm bg-white/30" />
                <div class="h-4 w-15 animate-pulse rounded-sm bg-white/30" />
              </template>
            </component>
          </template>
        </PlaceholderList>
      </div>
    </section>
  </div>
</template>

<script setup lang="ts">
import { useAsyncState } from "@vueuse/core";
import { ref, watch } from "vue";
import { RouterLink } from "vue-router";

import { LibraryController, PlayerController } from "@/rpc.generated";
import FallbackImage from "@/components/FallbackImage.vue";
import { isAlbum, isSong, linkToItem, type JellyfinItem } from "@/utils";
import { useEmitterOn } from "@/events";
import PlaceholderList from "@/components/PlaceholderList.vue";
import { Play } from "@boxicons/vue";

const itemsPerRow = 15;

const { state: sections } = useAsyncState(() => LibraryController.getHomeScreenSections(), []);

const sectionItems = ref<Awaited<ReturnType<typeof LibraryController.getHomeScreenSectionItems>>[]>([]);

useEmitterOn("reload", async () => {
  sectionItems.value = [];

  // Don't re-execute the useAsyncState because that will momentarily make the sections array empty,
  // messing with the scroll state.
  sections.value = await LibraryController.getHomeScreenSections();
});

watch(sections, (sections) => {
  for (let i = 0; i < sections.length; i++) {
    const section = sections[i];

    LibraryController.getHomeScreenSectionItems(section.id, itemsPerRow).then((items) => {
      sectionItems.value[i] = items;
    });
  }
});

async function playItem(item: JellyfinItem) {
  if (isSong(item)) {
    const albumSongs = await LibraryController.getContainerSongs(item.albumID);
    const songIndex = albumSongs.findIndex((s) => s.id == item.id);

    if (songIndex >= 0)
      await PlayerController.playSong(
        item.albumID,
        albumSongs.findIndex((s) => s.id == item.id),
      );
  } else {
    await PlayerController.playSong(item.id, 0);
  }
}
</script>
