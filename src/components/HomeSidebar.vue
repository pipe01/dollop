<template>
  <div class="mb-2 px-2">
    <h1 class="mt-2 mb-5 font-bold text-white">Your Library</h1>

    <div class="mb-1 flex gap-2">
      <button
        class="cursor-pointer rounded-full bg-neutral-800 px-3 py-1 text-sm transition-colors duration-100 hover:bg-neutral-700 data-[active=true]:bg-white data-[active=true]:text-black"
        :data-active="currentTab == 'Albums'"
        @click="currentTab = 'Albums'"
      >
        Albums
      </button>
      <button
        class="cursor-pointer rounded-full bg-neutral-800 px-3 py-1 text-sm transition-colors duration-100 hover:bg-neutral-700 data-[active=true]:bg-white data-[active=true]:text-black"
        :data-active="currentTab == 'Playlists'"
        @click="currentTab = 'Playlists'"
      >
        Playlists
      </button>
    </div>
  </div>

  <div class="mb-1 flex px-2">
    <SmallSearchBox @input="(v) => (searchQuery = v)" />
  </div>

  <SongContainerList
    :kind="tabToKind[currentTab]"
    :item-height="64"
    :search-query="searchQuery"
    data-testid="sidebar-albums"
  >
    <template v-slot="{ item, index, searchQuery }">
      <component
        v-if="item"
        :is="isPlaylist(item) ? PlaylistContextMenu : 'div'"
        :playlist="item"
        @delete="deletePlaylist(item as Playlist)"
      >
        <router-link
          class="group grid cursor-pointer grid-cols-[auto_1fr] items-center gap-3 rounded-md p-2 font-medium hover:bg-white/6 active:hover:bg-black"
          :to="{ name: currentTab == 'Albums' ? 'album' : 'playlist', params: { id: item.id[1] } }"
          :data-playing="isEqual(app.playerState?.current_context, item.id) ? true : undefined"
          active-class="bg-white/10 hover:bg-white/25! active:hover:bg-white/30!"
          data-testid="sidebar-album"
        >
          <div class="relative size-12 overflow-hidden rounded-md">
            <img
              class="size-full object-cover"
              width="48"
              height="48"
              :src="app.getItemArtUrl(item, 48)"
              loading="lazy"
            />

            <div class="absolute inset-0 flex items-center justify-center bg-black/40 not-group-hover:invisible">
              <Play pack="filled" size="md" />
            </div>
          </div>

          <div class="flex min-w-0 flex-col">
            <p class="truncate text-sm group-data-playing:text-blue-400">
              <MatchHighlighter :text="item.title" :query="searchQuery" />
            </p>
            <p class="truncate text-sm text-white/75">
              <MatchHighlighter :text="isAlbum(item) ? item.artists.join(', ') : 'Playlist'" :query="searchQuery" />
            </p>
          </div>
        </router-link>
      </component>

      <div v-else class="grid grid-cols-[auto_1fr] items-center gap-3 p-2" data-testid="sidebar-album-placeholder">
        <div class="size-12 animate-pulse rounded-md bg-white/30"></div>

        <div class="flex min-w-0 flex-col gap-2">
          <div
            class="h-3 animate-pulse truncate rounded-sm bg-white/30 text-sm"
            :style="{ width: 50 + (Math.sin(index) + 1) * 50 + 'px' }"
          ></div>
          <div
            class="h-3 animate-pulse truncate rounded-sm bg-white/30 text-sm"
            :style="{ width: 30 + (Math.cos(index * 3) + 1) * 30 + 'px' }"
          ></div>
        </div>
      </div>
    </template>
  </SongContainerList>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { isEqual } from "lodash";
import { Play } from "@boxicons/vue";

import SongContainerList from "./SongContainerList.vue";
import SmallSearchBox from "@/components/SmallSearchBox.vue";

import { isAlbum, isPlaylist, reloadLibrary } from "@/utils";
import MatchHighlighter from "./MatchHighlighter.ts";
import { useAppStore } from "@/state/app.ts";

import { ItemKind, Playlist } from "@/generated/types";
import PlaylistContextMenu from "./contextMenu/PlaylistContextMenu.vue";
import { libraryDeleteItems } from "@commands";

type Tab = "Albums" | "Playlists";

const app = useAppStore();

const currentTab = ref<Tab>("Albums");

const tabToKind: Record<Tab, ItemKind> = {
  Albums: "Album",
  Playlists: "Playlist",
};

const searchQuery = ref<string>();

async function deletePlaylist(playlist: Playlist) {
  await libraryDeleteItems([playlist.id]);

  await reloadLibrary();
}
</script>
