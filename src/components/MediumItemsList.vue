<template>
  <div class="mb-1 flex px-2">
    <SmallSearchBox @input="(v) => (searchQuery = v)" />
  </div>

  <PlaceholderList
    class="grow"
    :item-height="64"
    :items="allItems"
    :query="searchQuery"
    :filter="filter"
    :placeholder-count="placeholderCount"
    @load-more="loadMoreItems"
  >
    <template v-slot:item="{ item, index }">
      <router-link
        v-if="item"
        class="group grid cursor-pointer grid-cols-[auto_1fr] items-center gap-3 rounded-md p-2 font-medium hover:bg-white/6 active:hover:bg-black"
        :to="{ name: kind == 'Album' ? 'album' : 'playlist', params: { id: item.id[1] } }"
        :data-playing="isEqual(app.playerState?.current_track?.album_id, item.id) ? true : undefined"
        active-class="bg-white/10 hover:bg-white/25! active:hover:bg-white/30!"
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
            <FontAwesomeIcon :icon="faPlay" size="lg" />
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

      <div v-else class="grid grid-cols-[auto_1fr] items-center gap-3 p-2">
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

    <template v-slot:empty>
      <div v-if="doneLoading" class="my-auto self-center px-3 text-center">
        <p class="mb-3 font-bold">Couldn't find &ldquo;{{ searchQuery }}&rdquo;</p>
        <p class="text-sm">Try searching again using a different spelling or keyword.</p>
      </div>
    </template>
  </PlaceholderList>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";

import SmallSearchBox from "@/components/SmallSearchBox.vue";
import PlaceholderList from "./PlaceholderList.vue";

import { libraryGetAlbums, libraryGetPlaylists } from "@/generated/commands";
import { useAppStore } from "@/state/app";
import { useEmitterOn } from "@/events";
import { ItemKind } from "@/generated/types";
import { isAlbum, type SongContainer } from "@/utils";
import MatchHighlighter from "./MatchHighlighter.ts";
import { isEqual } from "lodash";

const props = defineProps<{
  kind: ItemKind;
}>();

const app = useAppStore();

const searchQuery = ref("");
const totalItemsCount = ref<number>();
const lastSeenCount = ref<number>(); // same as totalItemsCount but it won't be reset on reload unless the kind changes
const allItems = ref<SongContainer[]>([]);
const doneLoading = ref(false);

const placeholderCount = computed(() =>
  doneLoading.value
    ? 0
    : totalItemsCount.value !== undefined && totalItemsCount.value > allItems.value.length
      ? totalItemsCount.value - allItems.value.length
      : (lastSeenCount.value ?? 30),
);

function reset() {
  if (isLoading) return;

  console.log("Reloading sidebar items");

  doneLoading.value = false;
  totalItemsCount.value = undefined;
  allItems.value.length = 0;

  loadMoreItems();
}

useEmitterOn("reload", reset);
watch(
  () => props.kind,
  () => {
    lastSeenCount.value = undefined;
    reset();
  },
);

let isLoading = false;
async function loadMoreItems() {
  if (isLoading) return;
  isLoading = true;

  try {
    console.log(`Loading more items, currently have ${allItems.value.length} out of ${totalItemsCount.value}`);

    const itemsPerPage = 25;
    const [items, totalCount] =
      props.kind == "Album"
        ? await libraryGetAlbums(allItems.value.length, itemsPerPage)
        : await libraryGetPlaylists(allItems.value.length, itemsPerPage);

    totalItemsCount.value = totalCount;
    lastSeenCount.value = totalCount;

    console.log(`Got ${items.length}, total is ${totalCount}`);

    allItems.value.push(...items);
    doneLoading.value = allItems.value.length >= totalCount;
  } finally {
    isLoading = false;
  }
}

function filter(item: SongContainer, query: string) {
  return (
    item.title.toLowerCase().includes(query) ||
    (isAlbum(item) && item.artists.some((r) => r.toLowerCase().includes(query)))
  );
}
</script>
