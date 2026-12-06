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

    <ComboboxContent class="bg-surface-raised absolute inset-x-0 top-full z-1 mt-1 h-100 max-h-[50vh] rounded-lg">
      <ScrollingContainer class="p-2 pe-0">
        <SearchBarItem
          v-for="item in libraryResults"
          :item="item?.result"
          @selected="() => onLibraryItemSelected(item?.item!)"
        />

        <ComboboxSeparator
          v-if="uniqueFinderResults?.length && libraryItems?.length"
          class="text-bold py-2 text-center text-sm text-white/70"
        >
          <div class="w-full border-t border-white/20" />
        </ComboboxSeparator>

        <SearchBarItem
          v-for="result in uniqueFinderResults"
          :item="result"
          @selected="() => onResultSelected(result!)"
        />
      </ScrollingContainer>
    </ComboboxContent>
  </ComboboxRoot>
</template>

<script setup lang="ts">
import { computed, ref, useTemplateRef, watch } from "vue";
import { Search } from "@boxicons/vue";
import { computedAsync, refDebounced } from "@vueuse/core";
import { ComboboxContent, ComboboxInput, ComboboxRoot, ComboboxSeparator } from "reka-ui";
import { useRouter } from "vue-router";

import { FinderController, FoundItemKind, LibraryController, LibraryItemKind, type FoundItem } from "@/rpc.generated";
import ScrollingContainer from "./ScrollingContainer.vue";
import { isAlbum, isArtist, linkToItem, type LibraryItem } from "@/utils.ts";
import SearchBarItem from "./items/SearchBarItem.vue";

const router = useRouter();

const query = ref("");
const debouncedQuery = refDebounced(query, 200);
const debouncedestQuery = refDebounced(query, 1000);

const open = ref(false);
const isOpen = computed({
  get: () => open.value && query.value !== "",
  set: (value) => (open.value = value),
});

const maxLibraryResults = 4;
const libraryItems = computedAsync<(LibraryItem | undefined)[]>(
  async (onCancel) => {
    const aborter = new AbortController();
    onCancel(() => aborter.abort());

    if (debouncedQuery.value) {
      const results = await LibraryController.search(
        debouncedQuery.value,
        [LibraryItemKind.Album, LibraryItemKind.Artist],
        0,
        maxLibraryResults,
        { abort: aborter.signal },
      );

      return results.page;
    } else {
      return [];
    }
  },
  Array.from({ length: maxLibraryResults }),
);
const libraryResults = computed(() =>
  libraryItems.value.map(
    (item) =>
      item && {
        item,
        result: {
          libraryId: item.id,
          images: item.primaryImage,
          kind: isAlbum(item) ? FoundItemKind.Album : FoundItemKind.Artist,
          musicBrainzId: isAlbum(item) ? item.mbReleaseGroupID : isArtist(item) ? item.mbArtistID : "",
          name: isArtist(item) ? item.name : item.title,
          artists: isAlbum(item) ? item.artists.map((a) => a.name) : undefined,
        } satisfies FoundItem,
      },
  ),
);

const finderResults = computedAsync<(FoundItem | undefined)[]>(async (onCancel) => {
  const aborter = new AbortController();
  onCancel(() => aborter.abort());

  if (debouncedestQuery.value) {
    try {
      return await FinderController.search(debouncedestQuery.value, null, { abort: aborter.signal });
    } catch (e) {
      return [];
    }
  } else return [];
});
const uniqueFinderResults = computed(() =>
  finderResults.value?.filter(
    (fr) => !fr || !libraryResults.value?.some((lr) => fr?.musicBrainzId == lr?.result.musicBrainzId),
  ),
);

watch(query, () => finderResults.value = Array.from({ length: 15 }));

const inputEl = useTemplateRef("input");
function onResultSelected(result: FoundItem) {
  if (result.libraryId) {
    inputEl.value?.$el.blur();
    router.push({ name: result.kind == FoundItemKind.Album ? "album" : "artist", params: { id: result.libraryId } });
    query.value = "";
  }
}
function onLibraryItemSelected(item: LibraryItem) {
  inputEl.value?.$el.blur();
  router.push(linkToItem(item));
  query.value = "";
}
</script>
