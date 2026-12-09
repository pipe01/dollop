<template>
  <ScrollingContainer class="bg-surface-deep flex h-[50vh] min-h-80 w-100 flex-col rounded-lg p-2 pt-2 shadow-lg/50">
    <div class="mb-1 flex items-center ps-2">
      <h3 class="text-lg font-bold">Downloads</h3>

      <TextTooltip
        text="Refresh"
        class="ms-auto cursor-pointer p-2 text-white/60 transition-colors hover:not-active:text-white"
        aria-label="Refresh"
        @click="refresh"
      >
        <RotateCw />
      </TextTooltip>
    </div>

    <div v-if="queue?.page.length === 0" class="mt-10 grid flex-1 place-items-center px-10">
      <p class="text-center text-sm text-white/80">No downloads in progress</p>
    </div>
    <template v-else-if="queue">
      <div
        v-for="item in queue.page"
        class="relative grid grid-cols-[auto_1fr_auto] items-center gap-3 rounded-md p-2 hover:bg-white/10"
      >
        <div
          class="bg-brand-600/8 pointer-events-none absolute inset-0.5 rounded-md"
          :style="{ right: (1 - item.progress) * 100 + '%' }"
        />

        <FallbackImage :src="item.images.thumbnail ?? item.images.full" :width="48" :height="48" class="rounded-md" />

        <div class="flex min-w-0 flex-col">
          <router-link
            :to="{ name: '/(dashboard)/find/album/[id]', params: { id: item.albumId } }"
            @click="close"
            class="min-w-0 truncate text-sm font-semibold hover:underline"
          >
            {{ item.name }}
          </router-link>
          <p class="min-w-0 truncate text-sm text-white/80">
            {{ item.artist }}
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

        <p class="text-sm text-white/80">{{ (item.progress * 100).toFixed(0) }}%</p>
      </div>
    </template>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { useAsyncState } from "@vueuse/core";

import { useEmitterOn } from "@/events";
import { DownloadStatus, FinderController } from "@/rpc.generated";
import ScrollingContainer from "./ScrollingContainer.vue";
import FallbackImage from "./FallbackImage.vue";
import { RotateCw } from "@boxicons/vue";
import TextTooltip from "./TextTooltip.vue";

const emit = defineEmits<{
  (ev: "close"): void;
}>();

const { state: queue, execute } = useAsyncState(() => FinderController.getDownloadingItems(null, 0, 10), null);
useEmitterOn("reload", () => execute());

const close = () => emit("close");

function refresh() {
  execute();
}
</script>
