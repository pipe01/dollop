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

    <div class="flex items-center justify-center py-2">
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
} from "reka-ui";

import { ConnectionController } from "@/rpc.generated.ts";
import TopSearchBar from "./TopSearchBar.vue";

const router = useRouter();

const canGoBack = ref(false);
const canGoForward = ref(false);

function updateNavState() {
  canGoBack.value = !!window.history.state?.back;
  canGoForward.value = !!window.history.state?.forward;
}

watch(router.currentRoute, updateNavState, { immediate: true });

async function onLogOut() {
  await ConnectionController.logOut();

  router.push("/");
}
</script>
