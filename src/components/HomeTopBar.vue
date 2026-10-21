<template>
  <div class="grid h-full w-full grid-cols-4">
    <div class="flex items-center ps-4">
      <router-link :to="{ name: 'dashboard' }">
        <AppIcon :size="32 / 48" />
      </router-link>
    </div>
    <div></div>
    <div></div>
    <div class="flex items-center justify-end">
      <Dropdown>
        <template v-slot:trigger>
          <button class="grid size-12 cursor-pointer items-center justify-center rounded-full bg-[#1f1f1f]">
            <User pack="filled" />
          </button>
        </template>
        <template v-slot:content>
          <DropdownItem @click="onLogOut" no-icon>Log out</DropdownItem>
        </template>
      </Dropdown>
    </div>
  </div>
</template>

<script setup lang="ts">
import { useRouter } from "vue-router";
import { User } from "@boxicons/vue";

import { logOut } from "../generated/commands.ts";

import Dropdown from "./Dropdown.vue";
import DropdownItem from "./DropdownItem.vue";
import AppIcon from "./AppIcon.vue";

const router = useRouter();

async function onLogOut() {
  await logOut();

  router.push("/");
}
</script>
