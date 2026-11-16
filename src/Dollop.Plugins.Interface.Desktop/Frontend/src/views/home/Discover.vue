<template>
  <div class="h-full overflow-hidden">
    <div class="relative w-full transition-[height] duration-300" :class="[isSearching ? 'h-0' : 'h-1/2']">
      <div class="absolute -bottom-12.5 flex w-full flex-col items-center justify-end">
        <h1 class="text-4xl font-bold tracking-tighter transition-opacity" :class="{ 'opacity-0': isSearching }">
          Find the missing piece.
        </h1>

        <div class="relative mt-7 overflow-hidden transition-[width]" :class="isSearching ? 'w-8/12' : 'w-100'">
          <input
            class="h-12.25 w-full border border-white/20 bg-[#1f1f1f] px-4 pe-10 text-center outline-0 transition-[border-radius] duration-300 focus:border-white/60"
            :class="isSearching ? 'w-8/12 rounded-b-4xl border-t-0' : 'w-100 rounded-full'"
            placeholder="Search for an album"
            v-model="searchQuery"
            ref="queryInput"
            @keypress.enter="submitSearch"
          />

          <button
            class="absolute top-1/2 right-0 -translate-y-1/2 cursor-pointer p-3"
            :class="searchQuery ? '' : 'pointer-events-none opacity-30'"
            @click="submitSearch"
          >
            <ChevronRight />
          </button>
        </div>
      </div>
    </div>

    <div
      class="flex h-full justify-center overflow-hidden transition-[padding,opacity] duration-300"
      :class="isSearching ? 'pt-12.5' : 'pointer-events-none pt-[30vh] opacity-0'"
    >
      <div
        class="flex min-h-0 flex-1 flex-col items-center pt-6 pb-10"
        :class="results ? 'overflow-y-auto' : 'overflow-hidden'"
        ref="resultsScroller"
      >
        <div v-if="error" class="flex items-center gap-2 rounded-sm bg-red-500 p-4 font-semibold text-black">
          <InfoCircle />
          {{ error }}
        </div>
        <template v-else>
          <div v-if="!results" v-for="index in 25" class="grid w-6/12 grid-cols-[auto_1fr] gap-3 p-2">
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
            class="group/result flex h-16 w-6/12 min-w-0 shrink-0 flex-col overflow-hidden rounded-lg p-2 transition-[height] not-data-expanded:cursor-pointer not-data-expanded:hover:not-active:bg-white/15 not-data-expanded:active:bg-white/5 data-expanded:bg-white/5"
            @click="expandedResult = result"
            :style="result == expandedResult ? { height: 70 + 50 * result.releases.length + 'px' } : {}"
            :data-expanded="result == expandedResult ? true : undefined"
          >
            <ContextMenuRoot>
              <ContextMenuTrigger class="flex w-full items-center gap-3">
                <FallbackImage
                  class="aspect-square rounded-md object-cover"
                  :width="48"
                  :height="48"
                  :src="`https:/${'/'}coverartarchive.org/release-group/${result.id}/front-250`"
                />

                <div class="flex flex-col truncate">
                  <div class="truncate text-sm font-semibold">{{ result.title }}</div>
                  <div class="truncate text-sm font-semibold opacity-65">{{ result.artists }}</div>
                </div>

                <div class="ms-auto flex shrink-0 flex-col items-end text-sm opacity-50">
                  <span>{{ result.type }}</span>
                  <span class="hidden group-hover/result:block group-data-expanded/result:block"
                    >{{ result.releases.length }} release{{ result.releases.length != 1 ? "s" : "" }}</span
                  >
                </div>
              </ContextMenuTrigger>
              <ContextMenuPortal>
                <ContextMenuContent class="min-w-60 rounded-sm bg-[#282828] p-1 text-sm shadow-lg shadow-black">
                  <ContextMenuItem
                    class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10"
                    @select="openBrowserItem(result.id, 'release-group')"
                  >
                    <ArrowOutUpRightSquare class="me-2 inline" size="xs" />
                    Open in browser
                  </ContextMenuItem>
                </ContextMenuContent>
              </ContextMenuPortal>
            </ContextMenuRoot>

            <Transition name="fade">
              <div v-if="result == expandedResult" class="flex flex-col p-2">
                <ContextMenuRoot v-for="release in result.releases">
                  <ContextMenuTrigger
                    class="group flex w-full items-center gap-3 rounded-md rounded-r-full p-1 hover:bg-white/5"
                  >
                    <FallbackImage
                      class="aspect-square rounded-md object-cover"
                      :width="42"
                      :height="42"
                      :src="`https:/${'/'}coverartarchive.org/release/${release.id}/front-250`"
                    />

                    <div class="flex flex-col truncate">
                      <div class="truncate text-sm font-semibold">{{ release.title }}</div>
                      <div class="truncate text-xs font-semibold opacity-65">{{ release.status }}</div>
                    </div>

                    <button
                      class="ms-auto cursor-pointer rounded-full bg-blue-600 p-2 not-group-hover:invisible hover:not-active:scale-103 hover:not-active:bg-blue-500"
                      @click="fetchRelease(result.full, release.full)"
                      title="Fetch"
                    >
                      <ArrowInDownSquareHalf />
                    </button>
                  </ContextMenuTrigger>
                  <ContextMenuPortal>
                    <ContextMenuContent class="min-w-60 rounded-sm bg-[#282828] p-1 text-sm shadow-lg shadow-black">
                      <ContextMenuItem
                        class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10"
                        @select="openBrowserItem(release.id, 'release')"
                      >
                        <ArrowOutUpRightSquare class="me-2 inline" size="xs" />
                        Open in browser
                      </ContextMenuItem>
                    </ContextMenuContent>
                  </ContextMenuPortal>
                </ContextMenuRoot>
              </div>
            </Transition>
          </div>
        </template>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, useTemplateRef, watch } from "vue";
import { useRouter } from "vue-router";
import { type IRelease, type IReleaseGroupMatch, MusicBrainzApi } from "musicbrainz-api";
import { ContextMenuContent, ContextMenuItem, ContextMenuPortal, ContextMenuRoot, ContextMenuTrigger } from "reka-ui";
import { ArrowInDownSquareHalf, ArrowOutUpRightSquare, ChevronRight, InfoCircle } from "@boxicons/vue";
import { openUrl } from "@tauri-apps/plugin-opener";

import FallbackImage from "@/components/FallbackImage.vue";
import { useResetScroll } from "@/utils";
// import { agentFetch } from "@commands";
import { useFocus } from "@vueuse/core";

const mbApi = new MusicBrainzApi({
  appName: "dollop",
  appVersion: "0.1.0",
  appContactInfo: "felipe@pipe01.net",
});

type Result = {
  full: IReleaseGroupMatch;
  id: string;
  title: string;
  artists: string;
  type: string | null;
  releases: {
    full: IRelease;
    id: string;
    title: string;
    status: string | null;
  }[];
};

const searchQuery = ref("");
const results = ref<Result[] | null>(null);
const isLoading = ref(false);
const error = ref<string | null>(null);

const router = useRouter();
const routeQuery = computed(() =>
  typeof router.currentRoute.value.query.q == "string" ? router.currentRoute.value.query.q : null,
);
watch(
  routeQuery,
  (q) => {
    searchQuery.value = q ?? "";
    if (q) doSearch();
    else reset();
  },
  { immediate: true },
);

const queryInputEl = useTemplateRef("queryInput");
const { focused: focusQuery } = useFocus(queryInputEl, { initialValue: true });

useResetScroll(useTemplateRef("resultsScroller"));

const expandedResult = ref<Result | null>(null);

const isSearching = computed(() => isLoading.value || results.value || error.value);

async function retry<T>(fn: () => Promise<T>): Promise<T | false> {
  let triesLeft = 4;
  while (true) {
    try {
      return await fn();
    } catch (e) {
      if (--triesLeft == 0) {
        return false;
      } else {
        await new Promise((r) => setTimeout(r, 1500));
      }
    }
  }
}

function reset() {
  results.value = null;
  error.value = null;
}

function submitSearch() {
  router.push({ ...router.currentRoute.value, query: { q: searchQuery.value } });
  focusQuery.value = false;
}

async function doSearch() {
  reset();
  isLoading.value = true;

  (document.activeElement as HTMLElement)?.blur();

  const result = await retry(() => mbApi.search("release-group", { query: searchQuery.value }));
  if (!result) {
    error.value = "Failed to search MusicBrainz. Please try again later.";
    isLoading.value = false;
    return;
  }

  results.value = result["release-groups"].map(
    (r) =>
      ({
        full: r,
        id: r.id,
        title: r.title,
        artists: r["artist-credit"]?.map((a) => a.name).join(", ") ?? "Unknown",
        type: r["primary-type"] ?? null,
        releases:
          r.releases?.map((r) => ({
            full: r,
            id: r.id,
            title: r.title,
            status: r.status ?? null,
          })) ?? [],
      }) satisfies Result,
  );
  isLoading.value = false;
}

function openBrowserItem(id: string, type: string) {
  openUrl(`https://musicbrainz.org/${type}/${id}`);
}

async function fetchRelease(group: IReleaseGroupMatch, release: IRelease) {
  const full = await retry(() => mbApi.lookup("release", release.id, ["media"]));
  console.log(JSON.stringify(group), JSON.stringify(full));

  const artists = group["artist-credit"]?.map((a) => a.name).join(", ");
  const artistsAliases = group["artist-credit"]
    ?.flatMap((a) => a.artist.aliases?.map((l) => l.name))
    .filter(Boolean)
    .join(", ");

  const prompt: string[] = [];
  prompt.push("Album context (MusicBrainz, cached; facts only):");
  prompt.push(
    `${artists} - "${release.title}" (${group["primary-type"]}, first released ${group["first-release-date"]}, ${group.count} releases)`,
  );
  prompt.push(`Tags: ${group.tags?.map((t) => t.name).join(", ")}. Also known as: ${artistsAliases}.`);

  const response = await agentFetch(prompt.join("\n"));
  alert(response);
}
</script>

<style lang="css" scoped>
.fade-enter-active,
.fade-leave-active {
  transition: opacity 0.25s ease;
}

.fade-enter-from,
.fade-leave-to {
  opacity: 0;
}
</style>
