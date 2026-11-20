<template>
  <div class="bg-panel flex h-screen justify-center overflow-y-auto pt-10">
    <div v-if="isCheckingStored">
      <h1>Connecting to server</h1>
    </div>
    <div v-else class="animate-appear-down flex w-80 flex-col">
      <AppIcon class="mb-5 self-center" />

      <h1 class="mb-5 text-center text-4xl font-bold tracking-tighter">Welcome back</h1>

      <div v-if="error" class="mb-3 flex items-center bg-red-600 p-4 wrap-anywhere">
        <AlertCircle pack="filled" size="sm" class="me-2 shrink-0" />
        {{ error }}
      </div>

      <form class="flex flex-col" @submit.prevent="onSubmit">
        <label for="connection" class="mb-1 text-sm font-semibold">Server software</label>
        <SelectRoot name="connection" v-model="connectionId">
          <SelectTrigger
            class="mb-3 flex items-center justify-between rounded-sm border border-[#7c7c7c] p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
          >
            <SelectValue placeholder="Select a server">
              <template #default="{ modelValue }">
                <div class="flex items-center gap-4">
                  <img :src="availableConnections!.find((c) => c.id == modelValue)?.icon" width="32" height="32" />
                  {{ availableConnections!.find((c) => c.id == modelValue)?.name }}
                </div>
              </template>
            </SelectValue>
            <SelectIcon />
          </SelectTrigger>
          <SelectPortal>
            <SelectContent
              position="popper"
              :side-offset="4"
              class="z-10 me-2 mt-2 min-w-(--reka-select-trigger-width) rounded-sm bg-[#282828] p-1 text-sm shadow-lg shadow-black"
            >
              <SelectViewport class="p-1">
                <SelectItem
                  v-for="conn in availableConnections"
                  :value="conn.id"
                  class="flex h-10 items-center px-2 outline-none data-highlighted:bg-white/10"
                >
                  <SelectItemText class="flex items-center gap-4 leading-6">
                    <img :src="conn.icon" width="32" height="32" />
                    {{ conn.name }}
                  </SelectItemText>
                </SelectItem>
              </SelectViewport>
            </SelectContent>
          </SelectPortal>
        </SelectRoot>

        <label for="baseUrl" class="mb-1 text-sm font-semibold"> Base URL </label>
        <div class="relative mb-3">
          <input
            type="text"
            id="baseUrl"
            v-model="baseUrl"
            required
            class="w-full rounded-sm border border-[#7c7c7c] p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
            placeholder="https://myserver.com"
          />

          <component
            v-if="urlIsValid !== null"
            :is="urlIsValid === true ? CheckCircle : AlertCircle"
            class="absolute top-1/2 -right-8 -translate-y-1/2"
            :class="[urlIsValid ? 'text-green-500' : 'text-red-500']"
            :title="urlIsValid ? 'Found valid server' : 'Couldn\'t find valid server'"
          />
        </div>

        <label for="username" class="mb-1 text-sm font-semibold">Username</label>
        <input
          type="text"
          id="username"
          v-model="username"
          required
          class="mb-3 rounded-sm border border-[#7c7c7c] p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
        />

        <label for="password" class="mb-1 text-sm font-semibold">Password</label>
        <input
          type="password"
          id="password"
          v-model="password"
          class="mb-3 rounded-sm border border-[#7c7c7c] p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
        />

        <button
          type="submit"
          class="mt-3 cursor-pointer rounded-full bg-brand-500 p-3 font-semibold text-black transition hover:bg-brand-400 hover:not-active:not-disabled:scale-105 disabled:cursor-not-allowed disabled:bg-brand-900"
          :disabled="isLoading"
        >
          Continue
        </button>
      </form>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, watch } from "vue";
import { useRouter } from "vue-router";
import debounce from "lodash/debounce";
import { AlertCircle, CheckCircle } from "@boxicons/vue";

import AppIcon from "../components/AppIcon.vue";

import { useAppStore } from "../state/app.ts";
import { emitter } from "@/events.ts";
import { ConnectionController } from "@/rpc.generated.ts";
import { useAsyncState } from "@vueuse/core";
import {
  SelectContent,
  SelectIcon,
  SelectItem,
  SelectItemText,
  SelectPortal,
  SelectRoot,
  SelectTrigger,
  SelectValue,
  SelectViewport,
} from "reka-ui";

const router = useRouter();
const redirect = router.currentRoute.value.query.redirect;

const isCheckingStored = ref(true);
const isLoading = ref(false);
const error = ref<string>();

const connectionId = ref("");
const baseUrl = ref("");
const username = ref("");
const password = ref("");

const urlIsValid = ref<boolean | null>(null);

const appState = useAppStore();

const { state: availableConnections } = useAsyncState(() => ConnectionController.getAvailableConnections(), null, {
  onSuccess(data) {
    connectionId.value = data![0].id;
  },
});

ConnectionController.checkSavedAuth()
  .then((baseUrl) => {
    if (baseUrl) {
      appState.baseUrl = baseUrl;
      router.replace(typeof redirect === "string" ? redirect : "/home");
    } else {
      isCheckingStored.value = false;
    }
  })
  .catch((e) => {
    emitter.emit("toast", {
      message: "Failed to connect using stored credentials: " + e,
      severity: "error",
      duration: 10000,
    });
    isCheckingStored.value = false;
  });

async function checkUrl() {
  const url = baseUrl.value;
  urlIsValid.value = null;

  try {
    new URL(url);
  } catch {
    return;
  }

  urlIsValid.value = (await ConnectionController.pingURL(connectionId.value, url)) && baseUrl.value == url;
}
const checkUrlThrottled = debounce(checkUrl, 500);

watch([baseUrl, connectionId], ([baseUrl, _]) => {
  if (!baseUrl) {
    checkUrlThrottled.cancel();
    urlIsValid.value = null;
  } else {
    checkUrlThrottled();
  }
});

async function onSubmit() {
  error.value = undefined;
  isLoading.value = true;

  try {
    await ConnectionController.logIn(connectionId.value, baseUrl.value, username.value, password.value);
    appState.baseUrl = baseUrl.value;

    router.replace({ name: "dashboard" });
  } catch (e: any) {
    error.value = e.message;
  } finally {
    isLoading.value = false;
  }
}
</script>
