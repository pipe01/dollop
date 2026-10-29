<template>
  <div class="h-full overflow-hidden">
    <div class="relative w-full transition-[height] duration-300" :class="[isExpanded ? 'h-0' : 'h-1/2']">
      <div class="absolute -bottom-12.5 flex w-full flex-col items-center justify-end">
        <h1 class="text-4xl font-bold tracking-tighter transition-opacity" :class="{ 'opacity-0': isExpanded }">
          Find the missing piece.
        </h1>

        <div class="relative mt-7 overflow-hidden transition-[width]" :class="isExpanded ? 'w-8/12' : 'w-100'">
          <input
            class="h-12.25 w-full border border-white/20 bg-[#3b3b3b] px-4 pe-10 text-center outline-0 transition-[border-radius] duration-300 focus:border-white/60"
            :class="isExpanded ? 'w-8/12 rounded-b-4xl border-t-0' : 'w-100 rounded-full'"
            placeholder="Search for an album"
            v-model="searchQuery"
            @keypress.enter="doSearch"
          />

          <button
            class="absolute top-1/2 right-0 -translate-y-1/2 cursor-pointer p-3"
            :class="searchQuery ? '' : 'pointer-events-none opacity-30'"
            @click="doSearch"
          >
            <ChevronRight />
          </button>
        </div>
      </div>
    </div>

    <div
      class="flex h-full justify-center overflow-hidden transition-[padding,opacity] duration-300"
      :class="isExpanded ? 'pt-12.5' : 'pointer-events-none pt-[30vh] opacity-0'"
    >
      <div
        class="flex min-h-0 flex-1 flex-col items-center pt-6 pb-10"
        :class="results ? 'overflow-y-auto' : 'overflow-hidden'"
      >
        <div v-if="error" class="flex items-center gap-2 rounded-sm bg-red-500 p-4 font-semibold text-black">
          <InfoCircle />
          {{ error }}
        </div>
        <template v-else>
          <div v-if="!results" v-for="index in 30" class="grid w-6/12 grid-cols-[auto_1fr] gap-3 p-2">
            <div class="size-12 animate-pulse rounded-md bg-white/30"></div>

            <div class="flex min-w-0 flex-col justify-center gap-2">
              <div
                class="h-3 animate-pulse rounded-sm bg-white/30 text-sm"
                :style="{ width: `calc(100% - ${(Math.sin(index * 2) + 1) * 50}px)` }"
              ></div>
              <div
                class="h-3 animate-pulse rounded-sm bg-white/30 text-sm"
                :style="{ width: 140 + (Math.cos(index * 3) + 1) * 30 + 'px' }"
              ></div>
            </div>
          </div>
          <div
            v-else
            v-for="result in results"
            class="grid w-6/12 cursor-pointer grid-cols-[auto_1fr_auto] gap-3 rounded-lg p-2 hover:not-active:bg-white/15 active:bg-black/10"
          >
            <FallbackImage
              class="aspect-square rounded-md object-cover"
              :width="48"
              :height="48"
              :src="`https:/${'/'}coverartarchive.org/release-group/${result.id}/front-250`"
            />

            <div class="flex flex-col justify-center">
              <div class="truncate text-sm font-semibold">{{ result.title }}</div>
              <div class="truncate text-sm font-semibold opacity-65">{{ result.artists }}</div>
            </div>

            <div class="flex flex-col justify-center">
              <span class="text-sm opacity-50">{{ result.type }}</span>
            </div>
          </div>
        </template>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { IReleaseGroupList, MusicBrainzApi } from "musicbrainz-api";

import FallbackImage from "@/components/FallbackImage.vue";
import { ChevronRight, InfoCircle } from "@boxicons/vue";

const mbApi = new MusicBrainzApi({
  appName: "dollop",
  appVersion: "0.1.0",
  appContactInfo: "felipe@pipe01.net",
});

type Result = {
  id: string;
  title: string;
  artists: string;
  type: string | null;
};

const searchQuery = ref("");
const results = ref<Result[] | null>(null);
const isLoading = ref(false);
const error = ref<string | null>(null);

const isExpanded = computed(() => isLoading.value || results.value || error.value);

async function doSearch() {
  results.value = null;
  error.value = null;
  isLoading.value = true;

  let result: IReleaseGroupList;

  let triesLeft = 4;
  while (true) {
    try {
      result = await mbApi.search("release-group", { query: searchQuery.value });
      break;
    } catch (e) {
      if (--triesLeft == 0) {
        error.value = "Failed to search MusicBrainz. Please try again later.";
        isLoading.value = false;
        return;
      } else {
        await new Promise((r) => setTimeout(r, 1500));
      }
    }
  }

  console.log(result);

  results.value = result["release-groups"].map(
    (r) =>
      ({
        id: r.id,
        title: r.title,
        artists: r["artist-credit"]?.map((a) => a.name).join(", ") ?? "Unknown",
        type: r["primary-type"] ?? null,
      }) satisfies Result,
  );
  isLoading.value = false;
}
</script>
