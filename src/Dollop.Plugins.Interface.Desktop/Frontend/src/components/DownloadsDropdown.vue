<template>
  <div class="bg-surface-deep flex h-[50vh] min-h-80 w-100 flex-col rounded-lg ps-2 pt-2 shadow-lg/50">
    <ScrollingContainer class>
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

      <div v-if="!isLoading && items.length == 0" class="mt-10 grid flex-1 place-items-center px-10">
        <p class="text-center text-sm text-white/80">No downloads in progress</p>
      </div>
      <ScrollAreaVirtualizer v-else ref="virtualizer" :options="items" v-slot="{ option: item }" :estimate-size="64">
        <div class="relative grid grid-cols-[auto_1fr_auto] items-center gap-3 rounded-md p-2 hover:bg-white/10">
          <template v-if="item">
            <div
              v-if="item.status == DownloadStatus.Ok"
              class="bg-brand-600/8 pointer-events-none absolute inset-0.5 rounded-md"
              :style="{ right: (1 - item.progress) * 100 + '%' }"
            />

            <FallbackImage
              :src="item.images.thumbnail ?? item.images.full"
              :width="48"
              :height="48"
              class="rounded-md"
            />

            <div class="flex min-w-0 flex-col">
              <span>
                <router-link
                  :to="{ name: '/(dashboard)/find/album/[id]', params: { id: item.albumId } }"
                  @click="close"
                  class="min-w-0 truncate text-sm font-semibold hover:underline"
                >
                  {{ item.name }}
                </router-link>
              </span>
              <p class="min-w-0 truncate text-sm text-white/80">
                <router-link
                  :to="{ name: '/(dashboard)/find/artist/[id]', params: { id: item.artistId } }"
                  @click="close"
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

            <p v-if="item.status == DownloadStatus.Ok" class="text-sm text-white/80">
              {{ (item.progress * 100).toFixed(0) }}%
            </p>
            <TextTooltip v-else :text="item.statusMessages ?? ''" :delay="0">
              <AlertCircle v-if="item.status == DownloadStatus.Warning" class="text-yellow-600" />
              <X v-else-if="item.status == DownloadStatus.Error" class="text-red-500" />
            </TextTooltip>
          </template>
          <template v-else>
            <div class="size-12 rounded-md bg-white/30" />
            <div class="flex min-w-0 flex-col gap-2">
              <div class="h-3 w-40 rounded-sm bg-white/30" />
              <div class="h-3 w-20 rounded-sm bg-white/30" />
            </div>
            <div class="h-3 w-10 rounded-sm bg-white/30" />
          </template>
        </div>
      </ScrollAreaVirtualizer>
    </ScrollingContainer>
  </div>
</template>

<script setup lang="ts">
import { computed, useTemplateRef } from "vue";
import { ScrollAreaVirtualizer } from "reka-ui";
import { throttle } from "lodash";
import { useIntervalFn } from "@vueuse/core";

import { useEmitterOn } from "@/events";
import { DownloadStatus, FinderController } from "@/rpc.generated";
import ScrollingContainer from "./ScrollingContainer.vue";
import FallbackImage from "./FallbackImage.vue";
import { AlertCircle, RotateCw, X } from "@boxicons/vue";
import TextTooltip from "./TextTooltip.vue";
import { useVirtualizedPages } from "@/utils.ts";

const emit = defineEmits<{
  (ev: "close"): void;
}>();

const { items, isLoading, resetWithoutClearing } = useVirtualizedPages(useTemplateRef("virtualizer"), (start, limit) =>
  FinderController.getDownloadingItems(null, start, limit),
);

const close = () => emit("close");

const refresh = throttle(() => resetWithoutClearing(), 1000, { trailing: false });

useEmitterOn("reload", refresh);

// Refresh faster if some items are still in progress
useIntervalFn(
  refresh,
  computed(() => (items.value.some((i) => i && i.status == DownloadStatus.Ok) ? 5000 : 30000)),
);
</script>
