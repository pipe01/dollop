<template>
  <ItemContextMenu :target="item && targetFor(item)">
    <component
      v-bind="$attrs"
      :is="item ? RouterLink : 'div'"
      class="group relative block min-w-0 rounded-lg p-3"
      :class="{ 'cursor-pointer': item }"
      :to="item ? linkToItem(item) : ''"
    >
      <template v-if="item">
        <!-- Background hover highlight -->
        <div
          class="absolute inset-3 rounded-lg transition-[background-color,inset] duration-200 ease-[cubic-bezier(0.3,0,0,1)] group-hover:inset-0 group-hover:group-not-active:bg-white/5 group-active:bg-black"
        />

        <div class="relative flex flex-col">
          <div class="relative mb-3 aspect-square">
            <FallbackImage :src="item.primaryImage.full" class="size-full rounded-md" />

            <div
              class="absolute right-2 bottom-0 transition-[opacity,bottom] duration-300 not-group-hover:opacity-0 group-hover:bottom-2"
            >
              <BrandedPlayButton @click.prevent="playItem" />
            </div>
          </div>

          <template v-if="isArtist(item)">
            <span class="truncate font-medium hover:underline" :title="item.name">{{ item.name }}</span>
          </template>
          <template v-else>
            <span class="truncate font-medium hover:underline" :title="item.title">{{ item.title }}</span>
            <span class="truncate text-sm text-white/75">
              <ArtistNameList v-if="isAlbum(item) || isSong(item)" :artists="item.artists" />
              <span v-else>Playlist</span>
            </span>
          </template>
        </div>
      </template>
      <template v-else>
        <div class="mb-4 aspect-square w-full rounded-md bg-white/30" :class="{ 'animate-pulse': isLoading }" />

        <div class="mb-2 h-4 w-4/6 rounded-sm bg-white/30" :class="{ 'animate-pulse': isLoading }" />
        <div class="h-4 w-2/6 rounded-sm bg-white/30" :class="{ 'animate-pulse': isLoading }" />
      </template>
    </component>
  </ItemContextMenu>
</template>

<script setup lang="ts">
import { RouterLink } from "vue-router";
import { isAlbum, isArtist, isSong, linkToItem, type LibraryItem } from "@/utils";
import { PlayerController } from "@/rpc.generated";
import FallbackImage from "../FallbackImage.vue";
import ArtistNameList from "../ArtistNameList.vue";
import BrandedPlayButton from "../BrandedPlayButton.vue";
import ItemContextMenu from "../contextMenu/ItemContextMenu.vue";
import { targetFor } from "../contextMenu/entries";

const props = defineProps<{
  item: LibraryItem | null | undefined;
  isLoading: boolean;
}>();

async function playItem() {
  const item = props.item;
  if (!item) return;

  if (isSong(item)) {
    await PlayerController.playSong(item.albumID, item.indexInAlbum);
  } else {
    await PlayerController.playSong(item.id, 0);
  }
}
</script>
