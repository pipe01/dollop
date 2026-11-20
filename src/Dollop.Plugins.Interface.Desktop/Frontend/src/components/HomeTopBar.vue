<template>
  <div class="grid h-full w-full grid-cols-[auto_1fr_auto]">
    <div class="flex items-center ps-4">
      <router-link :to="{ name: 'dashboard' }">
        <AppIcon :size="32 / 48" />
      </router-link>
    </div>
    <!-- <div class="flex items-center justify-center">
      <div class="flex gap-2 rounded-full bg-surface-raised">
        <router-link
          :to="{ name: 'dashboard' }"
          class="cursor-pointer rounded-full bg-white px-3 py-2 font-semibold text-black"
          >Play</router-link
        >
        <router-link
          :to="{ name: 'discover' }"
          class="cursor-pointer rounded-full px-3 py-2 font-semibold text-white/70"
          >Discover</router-link
        >
      </div>
    </div> -->
    <div class="flex items-center justify-end">
      <DropdownMenuRoot>
        <DropdownMenuTrigger>
          <button class="grid size-12 cursor-pointer items-center justify-center rounded-full bg-surface-deep">
            <User pack="filled" />
          </button>
        </DropdownMenuTrigger>
        <DropdownMenuPortal>
          <DropdownMenuContent
            class="z-10 me-2 mt-2 min-w-60 rounded-sm bg-surface-raised p-1 text-sm shadow-lg shadow-black"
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
import { useRouter } from "vue-router";
import { User } from "@boxicons/vue";
import {
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuPortal,
  DropdownMenuRoot,
  DropdownMenuTrigger,
} from "reka-ui";

import AppIcon from "./AppIcon.vue";
import { ConnectionController } from "@/rpc.generated.ts";

const router = useRouter();

async function onLogOut() {
  await ConnectionController.logOut();

  router.push("/");
}
</script>
