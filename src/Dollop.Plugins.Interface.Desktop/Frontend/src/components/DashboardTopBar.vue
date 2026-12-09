<template>
  <div class="grid h-full w-full grid-cols-[auto_1fr_auto]">
    <div class="flex items-center ps-4">
      <router-link to="/" class="me-2">
        <img src="/icon.svg" width="45" height="45" />
      </router-link>

      <button
        class="group cursor-pointer p-2 disabled:cursor-not-allowed"
        aria-label="History back"
        :disabled="!canGoBack ? true : undefined"
        @click="router.back()"
      >
        <div
          class="size-3 rotate-45 border-b-2 border-l-2 border-white/70 transition-colors group-hover:group-not-active:group-not-disabled:border-white group-disabled:border-white/20"
        />
      </button>
      <button
        class="group cursor-pointer p-2 disabled:cursor-not-allowed"
        aria-label="History forwards"
        :disabled="!canGoForward ? true : undefined"
        @click="router.forward()"
      >
        <div
          class="size-3 rotate-225 border-b-2 border-l-2 border-white/70 transition-colors group-hover:group-not-active:group-not-disabled:border-white group-disabled:border-white/20"
        />
      </button>
    </div>

    <div class="flex items-center justify-center gap-3 py-2">
      <ToggleGroupRoot
        :model-value="mode"
        type="single"
        class="border-surface-deep relative flex h-full shrink-0 items-center gap-1 rounded-full border-2 text-sm font-semibold"
        aria-label="Section"
        @update:model-value="onModeSelected"
      >
        <!-- Selected background -->
        <div
          class="bg-surface-deep absolute z-0 h-full w-1/2 rounded-full transition-[left] ease-out"
          :class="[mode == 'library' ? 'left-0' : 'left-1/2']"
        />

        <TextTooltip
          v-for="option in modes"
          :text="hasUpdate[option.value] ? `${option.name} has been updated, press F5 to reload` : option.name"
          as-child
        >
          <ToggleGroupItem
            v-slot="{ state }"
            :key="option.value"
            :value="option.value"
            :aria-label="option.name"
            class="relative z-1 h-full rounded-full"
          >
            <div
              :data-state="state"
              class="grid h-full cursor-pointer place-items-center rounded-full px-3 text-white/50 transition-colors hover:text-white/90 not-hover:data-[state=on]:text-white/70"
            >
              <component :is="option.icon" />
            </div>

            <span
              v-if="hasUpdate[option.value]"
              class="bg-brand-500 ring-surface-deep pointer-events-none absolute right-2.5 bottom-2.5 size-2.5 rounded-full ring-2"
            />
          </ToggleGroupItem>
        </TextTooltip>
      </ToggleGroupRoot>

      <TopSearchBar class="h-full max-w-100 flex-1" />
    </div>

    <div class="flex items-center justify-end gap-2">
      <DropdownMenuRoot v-if="finder.isConnected" v-model:open="isDownloadPanelOpen">
        <DropdownMenuTrigger
          class="cursor-pointer p-2 text-white/60 transition-colors hover:text-white"
          aria-label="See downloads"
        >
          <ArrowInDownSquareHalf pack="filled" />
        </DropdownMenuTrigger>
        <DropdownMenuPortal>
          <DropdownMenuContent align="end" :side-offset="8">
            <DownloadsDropdown @close="isDownloadPanelOpen = false" />
          </DropdownMenuContent>
        </DropdownMenuPortal>
      </DropdownMenuRoot>

      <DropdownMenuRoot>
        <DropdownMenuTrigger>
          <button class="bg-surface-deep grid size-12 cursor-pointer items-center justify-center rounded-full">
            <User pack="filled" />
          </button>
        </DropdownMenuTrigger>
        <DropdownMenuPortal>
          <DropdownMenuContent
            :side-offset="8"
            class="bg-surface-raised z-10 me-2 min-w-60 rounded-sm p-1 text-sm shadow-lg shadow-black"
          >
            <DropdownMenuItem
              class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10"
              @select="onLogOut"
            >
              Log out
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenuPortal>
      </DropdownMenuRoot>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onUnmounted, reactive, ref, watch } from "vue";
import { useRouter } from "vue-router";
import { AlbumCovers, ArrowInDownSquareHalf, Binocular, User } from "@boxicons/vue";
import {
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuPortal,
  DropdownMenuRoot,
  DropdownMenuTrigger,
  ToggleGroupItem,
  ToggleGroupRoot,
} from "reka-ui";

import { ConnectionController, LibraryController } from "@/rpc.generated.ts";
import TopSearchBar from "./TopSearchBar.vue";
import { useCurrentMode } from "@/utils.ts";
import TextTooltip from "./TextTooltip.vue";
import { useEmitterOn } from "@/events.ts";
import { useFinderStore } from "@/state/finder.ts";
import DownloadsDropdown from "./DownloadsDropdown.vue";

const router = useRouter();
const finder = useFinderStore();

const isDownloadPanelOpen = ref(false);

const modes = [
  { value: "library", name: "Your Library", icon: AlbumCovers },
  { value: "find", name: "Discovery", icon: Binocular },
] as const;
const mode = useCurrentMode();
const hasUpdate: Record<(typeof modes)[number]["value"], boolean> = reactive({
  library: false,
  find: false,
});

// Clicking the already-active item deselects it, treat that as "go to this mode's home page" instead.
// TODO: if we are on a library item that has a discovery counterpart go to it and viceversa
function onModeSelected(v: unknown) {
  mode.value = (v || mode.value) as typeof mode.value;
}

const canGoBack = ref(false);
const canGoForward = ref(false);

function updateNavState() {
  canGoBack.value = !!window.history.state?.back;
  canGoForward.value = !!window.history.state?.forward;
}

watch(router.currentRoute, updateNavState, { immediate: true });

async function onLogOut() {
  await ConnectionController.logOut("library");

  router.push("/setup");
}

function onLibraryUpdate() {
  hasUpdate.library = true;
}
LibraryController.events.on("Updated", onLibraryUpdate);
onUnmounted(() => LibraryController.events.off("Updated", onLibraryUpdate));

useEmitterOn("reload", () => modes.forEach((m) => (hasUpdate[m.value] = false)));
</script>
