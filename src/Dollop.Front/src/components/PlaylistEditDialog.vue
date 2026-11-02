<template>
  <DialogRoot v-model:open="isOpen">
    <DialogPortal>
      <DialogOverlay class="fixed inset-0 z-30 bg-black/70" />
      <DialogContent class="fixed inset-0 z-31 grid items-center justify-center" @escapeKeyDown.prevent="closeDialog">
        <form class="color-white relative w-120 rounded-lg bg-[#282828] p-5 pt-4 outline-0" @submit.prevent="save">
          <DialogTitle class="mb-5 text-2xl font-bold">Edit details</DialogTitle>

          <button
            class="absolute top-4 right-4 rounded-full p-1 text-white/60 outline-0 hover:not-active:bg-white/15 active:bg-white/25"
            @click.prevent="closeDialog"
          >
            <X size="sm" />
          </button>

          <div v-if="showSaveWarning" class="mb-4 flex items-center rounded-sm bg-blue-500 p-1.5 text-xs">
            <InfoCircle size="xs" class="me-1" />
            Press save to keep changes you've made.
          </div>

          <div class="grid grid-cols-[auto_1fr] grid-rows-[auto_1fr] gap-4">
            <div class="relative row-span-2 size-45 shadow-xl/50">
              <FallbackImage
                :src="pickedImage?.blobUrl ?? app.getItemArtUrl(playlist)"
                class="size-full object-cover"
              />

              <div
                class="absolute inset-0 flex flex-col items-center justify-center not-hover:opacity-0 hover:bg-black/70"
                @click="pickFile"
              >
                <Pencil size="lg" />
                Choose photo
              </div>
            </div>

            <input
              type="text"
              class="rounded-sm bg-[#3d3d3d] p-2 text-sm"
              placeholder="Add a name"
              v-model="pickedTitle"
            />

            <textarea
              class="rounded-sm bg-[#3d3d3d] p-2 text-sm"
              v-model="pickedOverview"
              placeholder="Add an optional overview"
            ></textarea>
          </div>

          <div class="mt-2 flex">
            <button
              class="ms-auto cursor-pointer rounded-full bg-white px-7 py-3 font-semibold text-black transition-transform hover:not-active:scale-105 hover:not-active:bg-white/97 active:bg-white/80"
            >
              Save
            </button>
          </div>
        </form>
      </DialogContent>
    </DialogPortal>
  </DialogRoot>
</template>

<script setup lang="ts">
import { computed, onUnmounted, ref, watch } from "vue";
import { DialogContent, DialogOverlay, DialogPortal, DialogRoot, DialogTitle } from "reka-ui";
import { open as openDialog } from "@tauri-apps/plugin-dialog";
import { readFile } from "@tauri-apps/plugin-fs";

import FallbackImage from "./FallbackImage.vue";

import { libraryEditPlaylist } from "@commands";
import type { Playlist } from "@/generated/types.ts";
import { useAppStore } from "@/state/app.ts";
import { InfoCircle, Pencil, X } from "@boxicons/vue";
import { emitter } from "@/events.ts";

defineOptions({
  inheritAttrs: false,
});

const emit = defineEmits<{
  (ev: "updated", title: string): void;
}>();

const props = defineProps<{
  playlist: Playlist;
}>();

const app = useAppStore();

const isOpen = defineModel<boolean>("open", { required: true });

const pickedTitle = ref("");
const pickedOverview = ref("");
const pickedImage = ref<{ path: string; blobUrl: string }>();

const hasChanges = computed(
  () =>
    pickedTitle.value != props.playlist.title || pickedOverview.value != props.playlist.overview || pickedImage.value,
);
const showSaveWarning = ref(false);

watch(isOpen, (isOpen) => {
  if (isOpen) {
    showSaveWarning.value = false;
    pickedTitle.value = props.playlist.title;
    pickedOverview.value = props.playlist.overview;
    pickedImage.value = undefined;
  }
});

watch([pickedTitle, pickedOverview, pickedImage], () => (showSaveWarning.value = false));

function closeDialog() {
  if (hasChanges.value) {
    if (showSaveWarning.value) {
      isOpen.value = false;
    } else {
      showSaveWarning.value = true;
    }
  } else {
    isOpen.value = false;
  }
}

onUnmounted(() => {
  if (pickedImage.value) URL.revokeObjectURL(pickedImage.value.blobUrl);
});

async function pickFile() {
  const filePath = await openDialog({
    multiple: false,
    directory: false,
    filters: [
      { name: "Image files", extensions: ["jpg", "jpeg", "png", "webp"] },
      { name: "All files", extensions: ["*"] },
    ],
  });

  if (!filePath) return;

  const file = await readFile(filePath);
  const blob = new Blob([file]);

  if (pickedImage.value) URL.revokeObjectURL(pickedImage.value.blobUrl);
  pickedImage.value = {
    path: filePath,
    blobUrl: URL.createObjectURL(blob),
  };
}

async function save() {
  if (pickedImage.value) {
    try {
      // TODO: enable once https://github.com/gpu-cli/openapi-to-rust/issues/108 is implemented
      // await librarySetItemImage(props.playlist.id, "Primary", pickedImage.value.path);
    } catch (e) {
      console.error(e);

      emitter.emit("toast", { message: "Failed to save playlist image", severity: "error" });
      return;
    }
  }

  try {
    await libraryEditPlaylist(props.playlist.id, pickedTitle.value, pickedOverview.value);
  } catch (e) {
    console.error(e);

    emitter.emit("toast", { message: "Failed to save playlist details", severity: "error" });
    return;
  }

  emit("updated", pickedTitle.value);
  isOpen.value = false;
}
</script>
