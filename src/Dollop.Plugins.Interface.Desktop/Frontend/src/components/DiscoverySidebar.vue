<template>
  <div class="grid size-full grid-rows-[auto_1fr] ps-2 pt-2">
    <div class="mb-2 px-2">
      <h1 class="mt-2 mb-2 font-bold text-white">Discovery</h1>
    </div>

    <ScrollingContainer>
      <ScrollAreaVirtualizer
        ref="virtualizer"
        :options="items"
        v-slot="{ option, virtualItem: { index } }"
        :estimate-size="estimateSize"
      >
        <ItemContextMenu v-if="option" :target="{ kind: 'foundArtist', artist: option }">
          <router-link
            class="relative"
            :to="{ name: '/(dashboard)/find/artist/[id]', params: { id: option.id } }"
            active-class="bg-white/10 hover:bg-white/25! active:hover:bg-white/30! rounded-md"
          >
            <div
              v-if="option.completion != null && option.completion != 1"
              class="bg-brand-600/8 pointer-events-none absolute inset-0.5 rounded-md"
              :style="{ right: (1 - option.completion) * 100 + '%' }"
            />
            <CompactListItem :image="option.images.thumbnail ?? option.images.full" rounded class="group">
              <template #name>{{ option.name }}</template>
              <template #subtitle>Artist</template>
              <template #addon>
                <div class="ms-auto flex items-center gap-2">
                  <TextTooltip v-if="!option.libraryId" as-child :delay="0" text="This artist is not in Your Libary">
                    <AlertCircle class="text-white/50" />
                  </TextTooltip>
                  <template v-else>
                    <span
                      v-if="option.completion != null && option.completion != 1"
                      class="text-sm text-white/50 group-hover:hidden"
                    >
                      {{ (100 * option.completion).toFixed(0) }}%
                    </span>
                    <TextTooltip as-child text="Open in Your Library">
                      <router-link
                        :to="{ name: 'artist', params: { id: option.libraryId } }"
                        class="rounded-full p-2 not-group-hover:hidden not-hover:text-white/60 hover:bg-white/10"
                      >
                        <AlbumCovers />
                      </router-link>
                    </TextTooltip>
                  </template>
                </div>
              </template>
            </CompactListItem>
          </router-link>
        </ItemContextMenu>
        <CompactListPlaceholder v-else :index />
      </ScrollAreaVirtualizer>
    </ScrollingContainer>
  </div>
</template>

<script setup lang="ts">
import { useTemplateRef } from "vue";
import { ScrollAreaVirtualizer } from "reka-ui";

import ScrollingContainer from "./ScrollingContainer.vue";
import CompactListItem, { estimateSize } from "./items/CompactListItem.vue";
import { useVirtualizedPages } from "@/utils.ts";
import { FinderController } from "@/rpc.generated.ts";
import CompactListPlaceholder from "./items/CompactListPlaceholder.vue";
import { useEmitterOn } from "@/events.ts";
import ItemContextMenu from "./contextMenu/ItemContextMenu.vue";
import { AlbumCovers, AlertCircle } from "@boxicons/vue";
import TextTooltip from "./TextTooltip.vue";

const { items, reset } = useVirtualizedPages(useTemplateRef("virtualizer"), (start, limit) => {
  return FinderController.getAllArtists(start, limit);
});

useEmitterOn("reload", reset);
</script>
