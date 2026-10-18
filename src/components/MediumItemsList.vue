<template>
  <div class="mb-1 flex px-2">
    <SmallSearchBox @input="(v) => (sidebarSearchQuery = v)" />
  </div>

  <div class="flex flex-col overflow-y-scroll" ref="scroller">
    <!-- Albums list -->
    <div
      v-if="doneLoading && filteredItems.length == 0 && sidebarSearchQuery.length > 0"
      class="my-auto self-center px-3 text-center"
    >
      <p class="mb-3 font-bold">Couldn't find &ldquo;{{ sidebarSearchQuery }}&rdquo;</p>
      <p class="text-sm">Try searching again using a different spelling or keyword.</p>
    </div>
    <router-link
      v-for="item in filteredItems"
      class="group grid cursor-pointer grid-cols-[auto_1fr] items-center gap-3 rounded-md p-2 hover:bg-white/7"
      :to="{ name: kind == 'Album' ? 'album' : 'playlist', params: { id: item.id[1] } }"
      :key="item.id[1]"
    >
      <div class="relative size-12 overflow-hidden rounded-md">
        <img class="size-full object-cover" width="48" height="48" :src="app.getItemArtUrl(item, 48)" loading="lazy" />

        <div class="absolute inset-0 flex items-center justify-center bg-black/40 not-group-hover:invisible">
          <FontAwesomeIcon :icon="faPlay" size="lg" />
        </div>
      </div>

      <div class="flex min-w-0 flex-col">
        <p class="truncate text-sm">{{ item.title }}</p>
        <p class="truncate text-sm text-white/75">
          {{ isAlbum(item) ? item.artists.join(", ") : "Playlist" }}
        </p>
      </div>
    </router-link>

    <!-- Album placeholders -->
    <div v-if="!doneLoading" ref="placeholders">
      <div v-for="i in placeholderCount" class="grid grid-cols-[auto_1fr] items-center gap-3 p-2">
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
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, ref, useTemplateRef, watch } from "vue";
import { useIntersectionObserver } from "@vueuse/core";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faPlay } from "@fortawesome/free-solid-svg-icons/faPlay";

import SmallSearchBox from "@/components/SmallSearchBox.vue";

import { libraryGetAlbums, libraryGetPlaylists } from "@/generated/commands";
import { useAppStore } from "@/state/app";
import { useEmitterOn } from "@/events";
import { ItemKind } from "@/generated/types";
import { isAlbum, type SongContainer } from "@/utils";

const props = defineProps<{
  kind: ItemKind;
}>();

const app = useAppStore();

const sidebarSearchQuery = ref("");
const totalItemsCount = ref<number>();
const lastSeenCount = ref<number>(); // same as totalItemsCount but it won't be reset on reload unless the kind changes
const allItems = ref<SongContainer[]>([]);
const doneLoading = ref(false);

const scroller = useTemplateRef("scroller");

const placeholderCount = computed(() =>
  doneLoading.value
    ? 0
    : totalItemsCount.value !== undefined && totalItemsCount.value > allItems.value.length
      ? totalItemsCount.value - allItems.value.length
      : (lastSeenCount.value ?? 30),
);
const placeholders = useTemplateRef("placeholders");

function reset() {
  console.log("Reloading sidebar items");

  doneLoading.value = false;
  totalItemsCount.value = undefined;
  allItems.value.length = 0;
  scroller.value!.scrollTop = 0;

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
async function loadMoreItems(): Promise<boolean> {
  if (isLoading) return true;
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
    doneLoading.value = allItems.value.length == totalCount;

    return true;
  } finally {
    isLoading = false;
  }
}

const { pause, resume } = useIntersectionObserver(placeholders, async ([entry]) => {
  if (entry.isIntersecting) {
    const hasMore = await loadMoreItems();

    if (hasMore) {
      // Recheck intersection in case we haven't loaded enough items to fill the space and the marker is still visible
      nextTick(() => {
        pause();
        resume();
      });
    }
  }
});

const filteredItems = computed(() => {
  const query = sidebarSearchQuery.value.toLowerCase();

  return allItems.value.filter(
    (a) =>
      a.title.toLowerCase().includes(query) || (isAlbum(a) && a.artists.some((r) => r.toLowerCase().includes(query))),
  );
});
</script>
