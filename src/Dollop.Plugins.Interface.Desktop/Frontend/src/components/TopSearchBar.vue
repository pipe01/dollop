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
      <ScrollingContainer class="p-2">
        <ItemContextMenu v-for="result in results" :target="{ kind: 'foundItem', item: result }">
          <ComboboxItem
            :key="result.musicBrainzId"
            :value="result.musicBrainzId"
            class="grid h-16 cursor-pointer grid-cols-[auto_1fr_auto] items-center gap-3 rounded-md p-2 hover:bg-white/10 data-highlighted:bg-white/10"
            :aria-label="result.name"
            @select="() => onResultSelected(result)"
          >
            <FallbackImage
              :width="48"
              :height="48"
              :src="result.images.thumbnail ?? result.images.full"
              class="shrink-0"
              :class="[result.kind == FoundItemKind.Album ? 'rounded-sm' : 'rounded-full']"
            />
            <div class="flex min-w-0 flex-col">
              <p class="truncate text-sm font-semibold">{{ result.name }}</p>
              <p class="truncate text-sm text-white/75">
                {{ FoundItemKind[result.kind] }}
                <template v-if="result.kind === FoundItemKind.Album && result.artists?.length">
                  •
                  {{ result.artists.join(", ") }}
                </template>
              </p>
            </div>
            <TextTooltip v-if="result.libraryId" text="Already in library">
              <CheckCircle class="text-brand-600 cursor-pointer" pack="filled" />
            </TextTooltip>
          </ComboboxItem>
        </ItemContextMenu>
      </ScrollingContainer>
    </ComboboxContent>
  </ComboboxRoot>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { CheckCircle, Search } from "@boxicons/vue";
import { computedAsync, refDebounced } from "@vueuse/core";
import { ComboboxContent, ComboboxInput, ComboboxItem, ComboboxRoot } from "reka-ui";
import { useRouter } from "vue-router";

import { FinderController, FoundItemKind, type FoundItem } from "@/rpc.generated";
import FallbackImage from "./FallbackImage.vue";
import ScrollingContainer from "./ScrollingContainer.vue";
import ItemContextMenu from "./contextMenu/ItemContextMenu.vue";
import TextTooltip from "./TextTooltip.vue";

const router = useRouter();

const query = ref("");
const debouncedQuery = refDebounced(query, 500);

const open = ref(false);
const isOpen = computed({
  get: () => open.value && query.value !== "",
  set: (value) => (open.value = value),
});

const results = computedAsync(async (onCancel) => {
  const aborter = new AbortController();
  onCancel(() => aborter.abort());

  if (debouncedQuery.value) return await FinderController.search(debouncedQuery.value, null, { abort: aborter.signal });
  else return [];
});

function onResultSelected(result: FoundItem) {
  if (result.libraryId) {
    router.push({ name: result.kind == FoundItemKind.Album ? "album" : "artist", params: { id: result.libraryId } });
    query.value = "";
  }
}
</script>
