<template>
  <div class="bg-panel flex h-screen justify-center pt-10 animate-appear-down overflow-y-auto">
    <div class="w-80 flex flex-col">
      <AppIcon class="self-center mb-5" />

      <h1 class="mb-5 text-center text-4xl font-bold tracking-tighter">
        Welcome back
      </h1>

      <div v-if="error" class="mb-3 bg-red-600 p-4 break-all">
        <FontAwesomeIcon :icon="faCircleExclamation" />
        {{ error }}
      </div>

      <form class="flex flex-col" @submit.prevent="onSubmit">
        <label for="baseUrl" class="mb-1 text-sm font-semibold">
          Base URL
        </label>
        <input
          type="text"
          id="baseUrl"
          v-model="baseUrl"
          required
          class="mb-3 rounded-sm border border-[#7c7c7c] p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
          placeholder="https://myserver.com"
        />

        <label for="username" class="mb-1 text-sm font-semibold">
          Username
        </label>
        <input
          type="text"
          id="username"
          v-model="username"
          required
          class="mb-3 rounded-sm border border-[#7c7c7c] p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
        />

        <label for="password" class="mb-1 text-sm font-semibold">
          Password
        </label>
        <input
          type="password"
          id="password"
          v-model="password"
          required
          class="mb-3 rounded-sm border border-[#7c7c7c] p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
        />

        <button
          type="submit"
          class="mt-3 cursor-pointer rounded-full bg-green-500 p-3 font-semibold text-black transition hover:bg-green-400 hover:not-active:not-disabled:scale-105 disabled:cursor-not-allowed disabled:bg-green-900"
          :disabled="isLoading"
        >
          Continue
        </button>
      </form>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { logIn } from "../generated/commands";
import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faCircleExclamation } from "@fortawesome/free-solid-svg-icons/faCircleExclamation";
import { useRouter } from "vue-router";
import AppIcon from "../components/AppIcon.vue";
import { useAppStore } from "../state/app.ts";

const router = useRouter();

const isLoading = ref(false);
const error = ref<string>();

const baseUrl = ref(***REMOVED***);
const username = ref(***REMOVED***);
const password = ref(***REMOVED***);

const appState = useAppStore();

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
