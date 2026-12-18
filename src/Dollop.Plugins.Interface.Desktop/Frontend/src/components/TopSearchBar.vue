<template>
  <ComboboxRoot
    v-model:open="isOpen"
    ignore-filter
    open-on-focus
    :reset-search-term-on-blur="false"
    :reset-search-term-on-select="false"
    class="bg-surface-deep group has-focus:bg-surface-raised hover:bg-surface-raised relative flex items-center rounded-full outline-2 outline-transparent transition-colors duration-400 has-focus:outline-white"
  >
    <ComboboxInput
      ref="input"
      v-model="query"
      class="peer absolute inset-0 rounded-full px-12 py-2 outline-0 placeholder:text-white/70"
      placeholder="What do you want to play?"
    />
    <Search
      :width="29"
      :height="29"
      class="ms-3 text-white/50 transition-colors duration-400 group-hover:text-white peer-focus:text-white"
    />

    <ComboboxContent
      class="bg-surface-raised absolute inset-x-0 top-full z-1 mt-1 h-100 max-h-[50vh] rounded-lg shadow-xl/50"
    >
      <ScrollingContainer class="p-2 pe-0">
        <SearchBarItem
          v-for="item in libraryItems"
          :item="item?.result"
          @selected="() => onLibraryItemSelected(item?.item!)"
        />

        <ComboboxSeparator
          v-if="showDiscoveryButton || (finderResults?.length && libraryItems?.length)"
          class="text-bold py-2 text-center text-sm text-white/70"
        >
          <div class="w-full border-t border-white/20" />
        </ComboboxSeparator>

        <div v-if="showDiscoveryButton" class="mt-4 flex flex-col items-center">
          <p class="text-white/80">Can't find what you're looking for?</p>
          <router-link
            to="/find"
            class="mt-3 rounded-full border border-white/50 px-5 py-1 text-sm font-bold text-white transition-transform duration-75 hover:border-white hover:not-active:scale-103"
            @click="isOpen = false"
          >
            Configure Discovery
          </router-link>
        </div>
        <SearchBarItem
          v-else
          v-for="result in finderResults"
          :item="result"
          @selected="() => onResultSelected(result!)"
        />
      </ScrollingContainer>
    </ComboboxContent>
  </ComboboxRoot>
</template>

<script setup lang="ts">
import { computed, ref, useTemplateRef } from "vue";
import { Search } from "@boxicons/vue";
import { computedAsync, refDebounced } from "@vueuse/core";
import { ComboboxContent, ComboboxInput, ComboboxRoot, ComboboxSeparator } from "reka-ui";
import { useRouter } from "vue-router";

import {
  ConnectionController,
  FinderController,
  LibraryController,
  LibraryItemKind,
  SearchResultKind,
  type SearchResult,
} from "@/rpc.generated";
import ScrollingContainer from "./ScrollingContainer.vue";
import { isAlbum, isArtist, isSong, linkToItem, type LibraryItem } from "@/utils.ts";
import SearchBarItem from "./items/SearchBarItem.vue";

const router = useRouter();

const query = ref("");
const debouncedQuery = refDebounced(query, 200);

const open = ref(false);
const isOpen = computed({
  get: () => open.value && query.value !== "",
  set: (value) => (open.value = value),
});

const showDiscoveryButton = ref(false);

const finderResults = ref<(SearchResult | undefined)[]>([]);

const maxLibraryResults = 4;
const libraryItems = computedAsync<({ item: LibraryItem; result: SearchResult } | undefined)[]>(
  async (onCancel) => {
    const aborter = new AbortController();
    onCancel(() => aborter.abort());

    showDiscoveryButton.value = false;

    if (debouncedQuery.value) {
      const results = await LibraryController.search(
        debouncedQuery.value,
        [LibraryItemKind.Album, LibraryItemKind.Artist, LibraryItemKind.Song],
        0,
        maxLibraryResults,
        { abort: aborter.signal },
      );
      const items = results.page.map((item) => ({
        item,
        result: {
          libraryId: item.id,
          images: item.primaryImage,
          kind: isAlbum(item) ? SearchResultKind.Album : isSong(item) ? SearchResultKind.Song : SearchResultKind.Artist,
          musicBrainzId: isAlbum(item) ? item.mbReleaseGroupID : isArtist(item) ? item.mbArtistID : isSong(item) ? item.mbTrackID : "",
          name: isArtist(item) ? item.name : item.title,
          artists: isAlbum(item) ? item.artists.map((a) => a.name) : undefined,
        } satisfies SearchResult,
      }));
      populateFinderResults(
        debouncedQuery.value,
        items.map((i) => i.result),
      );

      return items;
    } else {
      return [];
    }
  },
  Array.from({ length: maxLibraryResults }),
);

let populateCounter = 0;
async function populateFinderResults(query: string, libraryResults: SearchResult[]) {
  const generation = ++populateCounter;
  finderResults.value = [];

  let connected = false;
  try {
    connected = await FinderController.isConnected();
    if (!connected) connected = await ConnectionController.checkSavedAuth("finder");
  } catch {}

  if (connected) {
    finderResults.value = Array.from({ length: 15 });

    const results = await FinderController.search(query, null);

    if (generation == populateCounter)
      finderResults.value = results.filter((fr) => !libraryResults.some((lr) => lr.musicBrainzId == fr.musicBrainzId));
  } else {
    showDiscoveryButton.value = true;
  }
}

const inputEl = useTemplateRef("input");
function onResultSelected(result: SearchResult) {
  if (result.libraryId) {
    inputEl.value?.$el.blur();
    router.push({ name: result.kind == SearchResultKind.Album ? "album" : "artist", params: { id: result.libraryId } });
    query.value = "";
  } else if (result.id) {
    router.push({
      name: result.kind == SearchResultKind.Album ? "/(dashboard)/find/album/[id]" : "/(dashboard)/find/artist/[id]",
      params: { id: result.id },
    });
  }
}
function onLibraryItemSelected(item: LibraryItem) {
  inputEl.value?.$el.blur();
  router.push(linkToItem(item));
  query.value = "";
}
</script>
