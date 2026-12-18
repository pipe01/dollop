<template>
  <ItemContextMenu v-if="item" :target="{ kind: 'searchResult', result: item }">
    <ComboboxItem
      :key="item.musicBrainzId"
      :value="item.musicBrainzId"
      class="grid h-16 cursor-pointer grid-cols-[auto_1fr_auto] items-center gap-3 rounded-md p-2 hover:bg-white/10 data-highlighted:bg-white/10"
      :aria-label="item.name"
      @select="$emit('selected')"
    >
      <FallbackImage
        :width="48"
        :height="48"
        :src="item.images.thumbnail ?? item.images.full"
        class="shrink-0"
        :class="[item.kind == SearchResultKind.Artist ? 'rounded-full' : 'rounded-sm']"
      />
      <div class="flex min-w-0 flex-col">
        <p class="truncate text-sm font-semibold">{{ item.name }}</p>
        <p class="truncate text-sm text-white/75">
          {{ SearchResultKind[item.kind] }}
          <template
            v-if="(item.kind === SearchResultKind.Album || item.kind === SearchResultKind.Song) && item.artists?.length"
          >
            •
            {{ item.artists.join(", ") }}
          </template>
          <template v-if="item.disambiguation">({{ item.disambiguation }})</template>
        </p>
      </div>
      <TextTooltip v-if="item.libraryId" text="Already in Your Library">
        <CheckCircle class="text-brand-600 cursor-pointer" pack="filled" />
      </TextTooltip>
      <TextTooltip v-else-if="!item.id" text="Add to Your Library">
        <PlusCircle class="cursor-pointer text-white/40" />
      </TextTooltip>
    </ComboboxItem>
  </ItemContextMenu>
  <div v-else class="grid h-16 grid-cols-[auto_1fr_auto] items-center gap-3 rounded-md p-2">
    <div class="size-12 rounded-sm bg-white/30" />
    <div class="flex min-w-0 flex-col gap-2">
      <div class="h-3 w-40 rounded-sm bg-white/30" />
      <div class="h-3 w-20 rounded-sm bg-white/30" />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ComboboxItem } from "reka-ui";
import { CheckCircle, PlusCircle } from "@boxicons/vue";

import { SearchResultKind, type SearchResult } from "@/rpc.generated";
import FallbackImage from "../FallbackImage.vue";
import ItemContextMenu from "../contextMenu/ItemContextMenu.vue";
import TextTooltip from "../TextTooltip.vue";

defineEmits<{
  (ev: "selected"): void;
}>();

defineProps<{
  item: SearchResult | null | undefined;
}>();
</script>
