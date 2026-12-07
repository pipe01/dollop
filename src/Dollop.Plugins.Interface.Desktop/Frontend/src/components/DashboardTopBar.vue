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
        class="flex h-full shrink-0 items-center gap-1 py-1.5 text-sm font-semibold"
        aria-label="Section"
        @update:model-value="onModeSelected"
      >
        <ToggleGroupItem
          v-for="option in modes"
          :key="option.value"
          :value="option.value"
          class="h-full cursor-pointer rounded-full px-3 text-white/50 transition-colors hover:text-white/80 data-[state=on]:bg-white/10 data-[state=on]:text-white"
        >
          {{ option.label }}
        </ToggleGroupItem>
      </ToggleGroupRoot>

      <TopSearchBar class="h-full max-w-100 flex-1" />
    </div>

    <div class="flex items-center justify-end">
      <DropdownMenuRoot>
        <DropdownMenuTrigger>
          <button class="bg-surface-deep grid size-12 cursor-pointer items-center justify-center rounded-full">
            <User pack="filled" />
          </button>
        </DropdownMenuTrigger>
        <DropdownMenuPortal>
          <DropdownMenuContent
            class="bg-surface-raised z-10 me-2 mt-2 min-w-60 rounded-sm p-1 text-sm shadow-lg shadow-black"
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
import { ref, watch } from "vue";
import { useRouter } from "vue-router";
import { User } from "@boxicons/vue";
import {
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuPortal,
  DropdownMenuRoot,
  DropdownMenuTrigger,
  ToggleGroupItem,
  ToggleGroupRoot,
} from "reka-ui";

import { ConnectionController } from "@/rpc.generated.ts";
import TopSearchBar from "./TopSearchBar.vue";
import { useCurrentMode } from "@/utils.ts";

const router = useRouter();

const modes = [
  { value: "library", label: "Library" },
  { value: "find", label: "Discovery" },
] as const;
const mode = useCurrentMode();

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
</script>
