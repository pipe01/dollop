<template>
  <h1 class="ms-2 mt-2 mb-5 font-bold text-white">Your Library</h1>

  <div class="mb-2 flex px-2">
    <SmallSearchBox @input="(v) => (sidebarSearchQuery = v)" />
  </div>

  <div class="flex grow flex-col overflow-y-scroll">
    <!-- Albums list -->
    <template v-if="loadedAlbums">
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
        :to="{ name: 'album', params: { id: album.id } }"
        :key="album.id"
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
    </template>

    <!-- Album placeholders -->
    <template v-else>
      <div v-for="i in 50" class="grid grid-cols-[auto_1fr] items-center gap-3 p-2">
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
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { useAsyncState } from "@vueuse/core";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";

import SmallSearchBox from "@/components/SmallSearchBox.vue";

import { libraryGetAlbums } from "@/generated/commands";
import { useAppStore } from "@/state/app";
import { useEmitterOn } from "@/events";

const sidebarSearchQuery = ref("");

const app = useAppStore();

const {
  state: albums,
  executeImmediate: reloadAlbums,
  isReady: loadedAlbums,
} = useAsyncState(() => libraryGetAlbums(), []);

useEmitterOn("reload", () => reloadAlbums());

const filteredAlbums = computed(() => {
  const query = sidebarSearchQuery.value.toLowerCase();

  return albums.value.filter(
    (a) => a.title.toLowerCase().includes(query) || a.artists.some((r) => r.toLowerCase().includes(query)),
  );
});
</script>
