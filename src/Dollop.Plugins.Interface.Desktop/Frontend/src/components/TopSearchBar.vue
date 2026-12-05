<template>
  <div
    class="bg-surface-deep group has-focus:bg-surface-raised hover:bg-surface-raised relative flex items-center rounded-full outline-2 outline-transparent transition-colors duration-400 has-focus:outline-white"
  >
    <input
      ref="input"
      type="text"
      class="peer absolute inset-0 rounded-full px-12 py-2 outline-0 placeholder:text-white/70"
      placeholder="What do you want to play?"
      v-model="query"
      @focus="onFocusInput"
      @blur="isFocused = false"
    />
    <Search
      :width="29"
      :height="29"
      class="ms-3 text-white/50 transition-colors duration-400 group-hover:text-white peer-focus:text-white"
    />

    <div v-if="isOpen" class="bg-surface-raised absolute inset-x-0 top-full z-5 mt-1 h-100 rounded-lg" ref="menu">
      <ScrollingContainer class="p-2">
        <div
          v-for="result in results"
          class="grid h-16 cursor-pointer grid-cols-[auto_1fr_auto] items-center gap-3 rounded-md p-2 hover:bg-white/10"
          :aria-label="result.name"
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
            <p class="truncate text-sm text-white/75">{{ FoundItemKind[result.kind] }}</p>
          </div>
          <div v-if="result.libraryId">
            <CheckCircle class="text-brand-600" pack="filled" />
          </div>
        </div>
      </ScrollingContainer>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, useTemplateRef, watch } from "vue";
import { CheckCircle, Search } from "@boxicons/vue";
import { computedAsync, onClickOutside, refDebounced } from "@vueuse/core";
import { FinderController, FoundItemKind } from "@/rpc.generated";
import FallbackImage from "./FallbackImage.vue";
import ScrollingContainer from "./ScrollingContainer.vue";

const menuEl = useTemplateRef("menu");
const inputEl = useTemplateRef("input");

const isOpen = ref(false);
const isFocused = ref(false);

const query = ref("");
const debouncedQuery = refDebounced(query, 500);

function onFocusInput() {
  isFocused.value = true;

  if (query.value) isOpen.value = true;
}

watch(query, () => (isOpen.value ||= isFocused.value));

onClickOutside(menuEl, () => (isOpen.value = false), { ignore: [inputEl] });

const results = computedAsync(async () => {
  if (debouncedQuery.value) return await FinderController.search(debouncedQuery.value, null);
  else return [];
});
</script>
