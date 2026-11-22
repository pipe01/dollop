<template>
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
              @click.prevent="playItem"
            >
              <Play pack="filled" class="text-black" />
            </button>
          </div>
        </div>

        <span class="truncate font-medium">{{ item.title }}</span>
        <span class="truncate text-sm text-white/75">
          <ArtistNameList v-if="isAlbum(item) || isSong(item)" :artists="item.artists" />
          <span v-else>Playlist</span>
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

<script setup lang="ts">
import { RouterLink } from "vue-router";
import { isAlbum, isSong, linkToItem, type LibraryItem } from "@/utils";
import { LibraryController, PlayerController } from "@/rpc.generated";
import FallbackImage from "../FallbackImage.vue";
import { Play } from "@boxicons/vue";
import ArtistNameList from "../ArtistNameList.vue";

const props = defineProps<{
  item: LibraryItem | null;
}>();

async function playItem() {
  const item = props.item;
  if (!item) return;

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
