<template>
  <div class="bg-panel animate-appear-down flex h-screen justify-center overflow-y-auto pt-10">
    <div v-if="isCheckingStored">
      <h1>Connecting to server</h1>
    </div>
    <div v-else class="flex w-80 flex-col">
      <AppIcon class="mb-5 self-center" />

      <h1 class="mb-5 text-center text-4xl font-bold tracking-tighter">Welcome back</h1>

      <div v-if="error" class="mb-3 bg-red-600 p-4 break-all">
        <FontAwesomeIcon :icon="faCircleExclamation" />
        {{ error }}
      </div>

      <form class="flex flex-col" @submit.prevent="onSubmit">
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
          <FontAwesomeIcon
            v-if="urlIsValid !== null"
            :icon="urlIsValid ? faCircleCheck : faCircleExclamation"
            class="absolute top-1/2 ms-2 -translate-y-1/2"
            :class="[urlIsValid ? 'text-green-500' : 'text-red-500']"
          />
        </div>

        <label for="username" class="mb-1 text-sm font-semibold"> Username </label>
        <input
          type="text"
          id="username"
          v-model="username"
          required
          class="mb-3 rounded-sm border border-[#7c7c7c] p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
        />

        <label for="password" class="mb-1 text-sm font-semibold"> Password </label>
        <input
          type="password"
          id="password"
          v-model="password"
          class="mb-3 rounded-sm border border-[#7c7c7c] p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
        />

        <button
          type="submit"
          class="mt-3 cursor-pointer rounded-full bg-blue-500 p-3 font-semibold text-black transition hover:bg-blue-400 hover:not-active:not-disabled:scale-105 disabled:cursor-not-allowed disabled:bg-blue-900"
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

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faCircleExclamation } from "@fortawesome/free-solid-svg-icons/faCircleExclamation";
import { faCircleCheck } from "@fortawesome/free-solid-svg-icons/faCircleCheck";

import AppIcon from "../components/AppIcon.vue";

import { checkSavedAuth, logIn } from "../generated/commands";
import { useAppStore } from "../state/app.ts";
import { emitter } from "@/events.ts";

const router = useRouter();
const redirect = router.currentRoute.value.query.redirect;

const isCheckingStored = ref(true);
const isLoading = ref(false);
const error = ref<string>();

const baseUrl = ref(""); // TODO: send a /System/Ping to the URL to give instant feedback
const username = ref("");
const password = ref("");

const urlIsValid = ref<boolean | null>(null);

const appState = useAppStore();

checkSavedAuth()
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

let currentAbort: AbortController | null = null;
async function checkUrl() {
  const url = baseUrl.value;
  urlIsValid.value = null;

  try {
    new URL(url);
  } catch {
    return;
  }

  currentAbort = new AbortController();

  const timeout = setTimeout(currentAbort.abort.bind(currentAbort), 5000);

  try {
    const resp = await fetch(`${url.replace(/\/*$/, "")}/System/Ping`, {
      signal: currentAbort.signal,
    });
    clearTimeout(timeout);

    urlIsValid.value = (await resp.json()) == "Jellyfin Server";
  } catch (e) {
    urlIsValid.value = false;
  }
}
const checkUrlThrottled = debounce(checkUrl, 500);

watch(baseUrl, (baseUrl) => {
  currentAbort?.abort();
  currentAbort = null;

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
    await logIn(baseUrl.value, username.value, password.value);
    appState.baseUrl = baseUrl.value;

    router.replace({ name: "dashboard" });
  } catch (e) {
    error.value = String(e);
  } finally {
    isLoading.value = false;
  }
}
</script>
