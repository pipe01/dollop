<template>
  <ContextMenuRoot>
    <ContextMenuTrigger v-bind="$attrs">
      <slot />
    </ContextMenuTrigger>

    <ContextMenuPortal>
      <ContextMenuContent class="bg-surface-raised min-w-60 rounded-sm p-1 text-sm shadow-lg shadow-black">
        <ContextMenuItem
          class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10"
          @select="showDeleteDialog = true"
        >
          <MinusCircle class="me-2 inline" size="xs" />
          Delete
        </ContextMenuItem>
      </ContextMenuContent>
    </ContextMenuPortal>
  </ContextMenuRoot>

  <AlertDialogRoot v-model:open="showDeleteDialog">
    <AlertDialogPortal>
      <AlertDialogOverlay class="fixed inset-0 z-30 bg-black/70" />
      <AlertDialogContent class="animate-appear-down fixed inset-0 z-31 grid items-center justify-center">
        <div class="w-90 rounded-lg bg-white p-6 text-black">
          <AlertDialogTitle class="mb-2 text-2xl font-semibold">Delete from Your Library?</AlertDialogTitle>

          <p class="text-sm">
            This will delete <b>{{ playlist.title }}</b> from <b>Your Library.</b>
          </p>

          <div class="mt-6 flex justify-end gap-3">
            <AlertDialogCancel class="cursor-pointer py-1 font-bold outline-0 hover:not-active:scale-103">
              Cancel
            </AlertDialogCancel>

            <AlertDialogAction
              class="cursor-pointer rounded-full bg-red-600 px-7 py-2 font-bold text-white hover:not-active:scale-103 active:bg-red-800"
              @click="deletePlaylist"
            >
              Delete
            </AlertDialogAction>
          </div>
        </div>
      </AlertDialogContent>
    </AlertDialogPortal>
  </AlertDialogRoot>
</template>

<script setup lang="ts">
import { ref } from "vue";
import {
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogOverlay,
  AlertDialogPortal,
  AlertDialogRoot,
  AlertDialogTitle,
  ContextMenuContent,
  ContextMenuItem,
  ContextMenuPortal,
  ContextMenuRoot,
  ContextMenuTrigger,
} from "reka-ui";
import { MinusCircle } from "@boxicons/vue";

import { reloadLibrary } from "@/utils";
import { emitter } from "@/events";
import { LibraryController, type Playlist } from "@/rpc.generated";

defineOptions({
  inheritAttrs: false
});

const props = defineProps<{
  playlist: Playlist;
}>();

const showDeleteDialog = ref(false);

async function deletePlaylist() {
  await LibraryController.deletePlaylists([props.playlist.id]);
  emitter.emit("deleted", props.playlist);

  await reloadLibrary();
}
</script>
