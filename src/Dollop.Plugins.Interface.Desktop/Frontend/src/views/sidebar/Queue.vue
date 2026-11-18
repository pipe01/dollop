<template>
  <div class="flex h-full flex-col">
    <div class="flex items-center px-4 py-4 pe-4">
      <h2 class="font-bold">Queue</h2>

      <button
        class="ms-auto cursor-pointer rounded-full p-1 text-gray-400 transition-colors hover:bg-white/10 hover:not-active:text-white active:bg-white/7"
        @click="$emit('close')"
        aria-label="Close"
      >
        <X size="sm" />
      </button>
    </div>

    <div class="min-h-0 flex-1 overflow-y-auto">
      <div v-if="app.playerState?.song" class="px-2 pt-5">
        <h3 class="mb-2 px-2 font-bold">Now playing</h3>

        <MediumListItem :item="app.playerState?.song" />
      </div>

      <div v-if="state?.queue.length ?? 0 > 0" class="px-2 pt-5">
        <div class="mb-2 flex justify-between px-2">
          <h3 class="font-bold">Next in queue</h3>

          <button
            class="origin-bottom cursor-pointer text-sm font-bold text-gray-400 transition duration-75 ease-linear hover:not-active:scale-104 hover:not-active:text-white"
            @click="SongQueueController.clearQueued()"
          >
            Clear queue
          </button>
        </div>

        <TransitionGroup name="list" tag="div">
          <MediumListItem v-for="item in state!.queue" :key="item.libraryID" :item="item" />
        </TransitionGroup>
      </div>

      <div v-if="context" class="px-2 pt-5">
        <h3 class="mb-2 px-2 font-bold">
          Next from:
          <router-link
            :to="{ name: isAlbum(context) ? 'album' : 'playlist', params: { id: context.libraryID } }"
            class="hover:underline"
          >
            {{ context.title }}
          </router-link>
        </h3>

        <MediumListItem v-for="item in nextUp" :key="item.libraryID" :item="item" />
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { X } from "@boxicons/vue";
import { computedAsync } from "@vueuse/core";
import { useObservable } from "@vueuse/rxjs";

import { useAppStore } from "@/state/app";
import { LibraryController, SongQueueController } from "@/rpc.generated";

import MediumListItem from "@/components/items/MediumListItem.vue";
import { isAlbum } from "@/utils";
import { TransitionGroup } from "vue";

defineEmits<{
  (ev: "close"): void;
}>();

const app = useAppStore();

const state = useObservable(SongQueueController.getState());
const nextUp = computedAsync(() => {
  if (!state.value || !app.playerState?.contextID) return null;

  return SongQueueController.getContextSongs(state.value.nextPosition, 15);
});

const context = computedAsync(async (onCancel) => {
  const contextID = app.playerState?.contextID;
  if (!contextID) return null;

  const abortController = new AbortController();
  onCancel(() => abortController.abort());

  const r = await Promise.all([
    LibraryController.lookupPlaylist(contextID, { abort: abortController.signal }),
    LibraryController.lookupAlbum(contextID, { abort: abortController.signal }),
  ]);
  return r.find(Boolean); // Get whichever one isn't null
});
</script>

<style lang="css" scoped>
.list-enter-active,
.list-leave-active {
  transition: all 0.25s ease;
}
.list-enter-from,
.list-leave-to {
  opacity: 0;
}
</style>
