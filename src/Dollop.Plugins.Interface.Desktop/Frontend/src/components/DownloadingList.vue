<template>
  <section v-if="queue?.page.length" class="group">
    <SectionHeader title="Downloading" :count="queue.total">
      <template #title="{ title }">
        <ExternalLink :href="finder.details?.linkToQueue" class="hover:underline">{{ title }}</ExternalLink>
      </template>
      <!-- <button
            aria-label="Refresh"
            class="inline cursor-pointer self-center text-white/60 not-group-hover:invisible hover:text-white"
          >
            <RefreshCw size="sm" />
          </button> -->
    </SectionHeader>
    <div class="flex flex-col gap-1">
      <div
        v-for="item in queue.page"
        :key="item.name"
        class="grid grid-cols-[auto_1fr_auto_12rem_2rem] items-center gap-3 rounded-md p-2 pe-4 hover:bg-white/6"
      >
        <FallbackImage :src="item.images.thumbnail ?? item.images.full" :width="48" :height="48" class="rounded-md" />
        <div class="flex min-w-0 flex-col">
          <p class="truncate text-sm font-semibold">
            <router-link
              :to="{ name: '/(dashboard)/find/album/[id]', params: { id: item.albumId } }"
              class="hover:underline"
            >
              {{ item.name }}
            </router-link>
          </p>
          <p class="truncate text-sm text-white/75">
            <router-link
              :to="{ name: '/(dashboard)/find/artist/[id]', params: { id: item.artistId } }"
              class="hover:underline"
            >
              {{ item.artist }}
            </router-link>
            •
            <span
              :class="{
                'text-yellow-600': item.status == DownloadStatus.Warning,
                'text-red-500': item.status == DownloadStatus.Error,
              }"
            >
              {{ item.stage }}
            </span>
          </p>
        </div>

        <TextTooltip v-if="item.status != DownloadStatus.Ok" :text="item.statusMessages ?? ''" :delay="0">
          <AlertCircle v-if="item.status == DownloadStatus.Warning" class="text-yellow-600" />
          <X v-else-if="item.status == DownloadStatus.Error" class="text-red-500" />
        </TextTooltip>
        <div v-else />

        <div class="h-1.5 overflow-hidden rounded-full bg-white/15">
          <div class="bg-brand-500 h-full rounded-full" :style="{ width: 100 * item.progress + '%' }" />
        </div>
        <span class="text-end text-sm text-white/75 tabular-nums">{{ (item.progress * 100).toFixed(0) }}%</span>
      </div>
    </div>
  </section>
</template>

<script setup lang="ts">
import { useAsyncState } from "@vueuse/core";

import { useEmitterOn } from "@/events";
import { DownloadStatus, FinderController } from "@/rpc.generated";
import SectionHeader from "./SectionHeader.vue";
import FallbackImage from "./FallbackImage.vue";
import { AlertCircle, X } from "@boxicons/vue";
import TextTooltip from "./TextTooltip.vue";
import ExternalLink from "./ExternalLink.vue";
import { useFinderStore } from "@/state/finder.ts";

const props = defineProps<{
  artistId?: string;
}>();

const finder = useFinderStore();

const { state: queue, execute } = useAsyncState(
  () => FinderController.getDownloadingItems(props.artistId ? [props.artistId] : null, 0, 10),
  null,
);
useEmitterOn("reload", () => execute());
</script>
