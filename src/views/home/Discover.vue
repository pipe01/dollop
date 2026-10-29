<template>
  <div class="h-full overflow-hidden">
    <div class="relative w-full transition-[height] duration-300" :class="[searchQuery ? 'h-0' : 'h-1/2']">
      <div class="absolute -bottom-12.5 flex w-full flex-col items-center justify-end">
        <h1 class="text-4xl font-bold tracking-tighter transition-opacity" :class="{ 'opacity-0': searchQuery }">
          Find the missing piece.
        </h1>

        <input
          class="mt-7 border border-white/20 bg-[#3b3b3b] px-4 py-3 text-center outline-0 transition-[width,border-radius] duration-300 focus:border-white/60"
          :class="searchQuery ? 'w-8/12 rounded-b-4xl border-t-0' : 'w-100 rounded-full'"
          placeholder="Search for an album"
          v-model="searchQuery"
        />
      </div>
    </div>

    <div
      class="flex h-full justify-center overflow-hidden transition-[padding,opacity] duration-400"
      :class="searchQuery ? 'pt-17' : 'pointer-events-none pt-[50vh] opacity-0'"
    >
      <div
        class="flex min-h-0 flex-1 flex-col items-center gap-3"
        :class="loaded ? 'overflow-y-auto' : 'overflow-hidden'"
      >
        <div v-for="index in 30" class="grid w-6/12 grid-cols-[auto_1fr] gap-3">
          <div class="size-12 animate-pulse rounded-md bg-white/30"></div>

          <div class="flex min-w-0 flex-col gap-2">
            <div
              class="h-3 animate-pulse truncate rounded-sm bg-white/30 text-sm"
              :style="{ width: `calc(100% - ${(Math.sin(index * 2) + 1) * 50}px)` }"
            ></div>
            <div
              class="h-3 animate-pulse truncate rounded-sm bg-white/30 text-sm"
              :style="{ width: 140 + (Math.cos(index * 3) + 1) * 30 + 'px' }"
            ></div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { MusicBrainzApi } from "musicbrainz-api";
import { debounce } from "lodash";

const mbApi = new MusicBrainzApi({
  appName: "dollop",
  appVersion: "0.1.0",
  appContactInfo: "felipe@pipe01.net",
});

const searchQuery = ref("");
const loaded = ref(false);

const doSearchDebounced = debounce(() => {}, 1000);
// mbApi.search("release", { query: "aimer blanc" }).then(o => console.log(o));
</script>
