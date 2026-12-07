<template>
  <ItemContextMenu :target="item && targetFor(item)">
    <component v-bind="$attrs" :is="item ? RouterLink : 'div'" :to="item ? linkToItem(item) : ''">
      <Card
        v-if="item"
        :name="isArtist(item) ? item.name : item.title"
        :image="item.primaryImage"
        @button-clicked="playItem"
      >
        <template #subtitle>
          <ArtistNameList v-if="isAlbum(item) || isSong(item)" :artists="item.artists" />
          <span v-else>Playlist</span>
        </template>
      </Card>
      <CardPlaceholder v-else />
    </component>
  </ItemContextMenu>
</template>

<script setup lang="ts">
import { RouterLink } from "vue-router";
import { isAlbum, isArtist, isSong, linkToItem, type LibraryItem } from "@/utils";
import { PlayerController } from "@/rpc.generated";
import ArtistNameList from "../ArtistNameList.vue";
import ItemContextMenu from "../contextMenu/ItemContextMenu.vue";
import { targetFor } from "../contextMenu/entries";
import Card from "./Card.vue";
import CardPlaceholder from "./CardPlaceholder.vue";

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
