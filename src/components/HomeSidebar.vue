<template>
  <div class="mb-2 px-2">
    <h1 class="mt-2 mb-5 font-bold text-white">Your Library</h1>

    <div class="mb-1 flex gap-2">
      <template v-if="currentTab === null">
        <div
          class="cursor-pointer rounded-full bg-neutral-800 px-3 py-1 text-sm transition-colors duration-100 hover:bg-neutral-700"
          @click="currentTab = 'Playlists'"
        >
          Playlists
        </div>
        <div
          class="cursor-pointer rounded-full bg-neutral-800 px-3 py-1 text-sm transition-colors duration-100 hover:bg-neutral-700"
          @click="currentTab = 'Albums'"
        >
          Albums
        </div>
      </template>
      <template v-else>
        <div
          class="grid size-7 cursor-pointer items-center justify-center rounded-full bg-neutral-800 p-1 text-sm text-white/60 transition-colors duration-100 hover:bg-neutral-700"
          @click="currentTab = null"
        >
          <FontAwesomeIcon :icon="faXmark" fixed-width />
        </div>
        <div class="rounded-full bg-white px-3 py-1 text-sm text-black">
          {{ currentTab }}
        </div>
      </template>
    </div>
  </div>

  <div class="mb-1 flex px-2">
    <SmallSearchBox @input="(v) => (sidebarSearchQuery = v)" />
  </div>

  <div class="flex grow flex-col overflow-y-scroll">
    <!-- Albums list -->
    <div
      v-if="filteredAlbums.length == 0 && sidebarSearchQuery.length > 0"
      class="my-auto self-center px-3 text-center"
    >
      <p class="mb-3 font-bold">Couldn't find &ldquo;{{ sidebarSearchQuery }}&rdquo;</p>
      <p class="text-sm">Try searching again using a different spelling or keyword.</p>
    </div>
    <router-link
      v-for="album in filteredAlbums"
      class="group grid cursor-pointer grid-cols-[auto_1fr] items-center gap-3 rounded-md p-2 hover:bg-white/7"
      :to="{ name: 'album', params: { id: album.id[1] } }"
      :key="album.id[1]"
    >
      <div class="relative size-12 overflow-hidden rounded-md">
        <img class="size-full object-cover" :src="app.getAlbumArtUrl(album)" />

        <div class="absolute inset-0 flex items-center justify-center bg-black/40 not-group-hover:invisible">
          <FontAwesomeIcon :icon="faPlay" size="lg" />
        </div>
      </div>

      <div class="flex min-w-0 flex-col">
        <p class="truncate text-sm">{{ album.title }}</p>
        <p class="truncate text-sm text-white/75">
          {{ album.artists.join(", ") }}
        </p>
      </div>
    </router-link>

    <!-- Album placeholders -->
    <div v-if="totalItemsCount && totalItemsCount > albums.length" ref="placeholders">
      <div v-for="i in totalItemsCount - albums.length" class="grid grid-cols-[auto_1fr] items-center gap-3 p-2">
        <div class="size-12 animate-pulse rounded-md bg-white/30"></div>

        <div class="flex min-w-0 flex-col gap-2">
          <div
            class="h-3 animate-pulse truncate rounded-sm bg-white/30 text-sm"
            :style="{ width: 50 + (Math.sin(i) + 1) * 50 + 'px' }"
          ></div>
          <div
            class="h-3 animate-pulse truncate rounded-sm bg-white/30 text-sm"
            :style="{ width: 30 + (Math.cos(i * 3) + 1) * 30 + 'px' }"
          ></div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, ref, useTemplateRef } from "vue";
import { useIntersectionObserver } from "@vueuse/core";
import { Mutex } from "async-mutex";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";
import { faXmark } from "@fortawesome/free-solid-svg-icons/faXmark";

import SmallSearchBox from "@/components/SmallSearchBox.vue";

import { libraryGetAlbums } from "@/generated/commands";
import { useAppStore } from "@/state/app";
import { useEmitterOn } from "@/events";
import { Album } from "@/generated/types";

type Tab = "Albums" | "Playlists";

const currentTab = ref<Tab | null>(null);
const sidebarSearchQuery = ref("");

const app = useAppStore();

const placeholders = useTemplateRef("placeholders");

const totalItemsCount = ref<number>(30);
const albums = ref<Album[]>([]);
const loadMutex = new Mutex();

async function loadMoreAlbums(): Promise<boolean> {
  return await loadMutex.runExclusive(async () => {
    if (albums.value.length == totalItemsCount.value) return false;

    console.log(`Loading more items, currently have ${albums.value.length} out of ${totalItemsCount.value}`);

    const [items, totalCount] = await libraryGetAlbums(albums.value.length, 25);

    totalItemsCount.value = totalCount;
    albums.value.push(...items);

    return true;
  });
}

const { pause, resume } = useIntersectionObserver(placeholders, async ([entry]) => {
  if (entry.isIntersecting) {
    const hasMore = await loadMoreAlbums();

    if (hasMore) {
      // Recheck intersection in case we haven't loaded enough items to fill the space and the marker is still visible
      nextTick(() => {
        pause();
        resume();
      });
    }
  }
});

useEmitterOn("reload", () => {
  console.log("Reloading sidebar items");
  albums.value = [];
});

const filteredAlbums = computed(() => {
  const query = sidebarSearchQuery.value.toLowerCase();

  return albums.value.filter(
    (a) => a.title.toLowerCase().includes(query) || a.artists.some((r) => r.toLowerCase().includes(query)),
  );
});
</script>
