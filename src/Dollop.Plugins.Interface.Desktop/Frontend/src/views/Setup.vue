<template>
  <div class="bg-surface flex h-screen justify-center overflow-y-auto pt-10">
    <div v-if="isCheckingStored">
      <h1>Connecting to server</h1>
    </div>
    <div v-else class="animate-appear-down flex w-80 flex-col">
      <img src="../../public/icon.svg" width="80" height="80" class="mb-5 self-center" />

      <h1 class="mb-5 text-center text-4xl font-bold tracking-tighter">Welcome back</h1>

      <div v-if="error" class="mb-3 flex items-center bg-red-600 p-4 wrap-anywhere">
        <AlertCircle pack="filled" size="sm" class="me-2 shrink-0" />
        {{ error }}
      </div>

      <form class="flex flex-col" @submit.prevent="onSubmit">
        <label for="connection" class="mb-1 text-sm font-semibold">Server software</label>
        <SelectRoot name="connection" v-model="connectionId">
          <SelectTrigger
            class="border-muted mb-3 flex items-center justify-between rounded-sm border p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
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
              class="bg-surface-raised z-10 me-2 mt-2 min-w-(--reka-select-trigger-width) rounded-sm p-1 text-sm shadow-lg shadow-black"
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

        <template v-if="availableMethods && availableMethods.length > 1">
          <label for="authMethod" class="mb-1 text-sm font-semibold">Authentication method</label>
          <select
            name="authMethod"
            class="border-muted mb-3 w-full appearance-none rounded-sm border p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
            v-model="authMethodId"
          >
            <option v-for="method in availableMethods" :value="method.id">{{ method.name }}</option>
          </select>
        </template>

        <label for="baseUrl" class="mb-1 text-sm font-semibold">Base URL</label>
        <div class="relative mb-3">
          <input
            type="text"
            id="baseUrl"
            v-model="baseUrl"
            required
            class="border-muted w-full rounded-sm border p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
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

        <template v-for="field in chosenAuthMethod?.fields">
          <label :for="field.id" class="mb-1 text-sm font-semibold">{{ field.label }}</label>
          <input
            :type="fieldKindToInputType(field.kind)"
            :id="field.id"
            v-model="fields[field.id]"
            :required="field.required ? true : undefined"
            class="border-muted mb-3 rounded-sm border p-2 outline-0 hover:not-focus:border-white focus:outline-2 focus:outline-white"
          />
        </template>

        <button
          type="submit"
          class="bg-brand-500 hover:bg-brand-400 disabled:bg-brand-900 mt-3 cursor-pointer rounded-full p-3 font-semibold text-black transition hover:not-active:not-disabled:scale-105 disabled:cursor-not-allowed"
          :disabled="isLoading"
        >
          Continue
        </button>
      </form>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { useRouter } from "vue-router";
import debounce from "lodash/debounce";
import { AlertCircle, CheckCircle } from "@boxicons/vue";

import { emitter } from "@/events.ts";
import { AuthenticationFieldKind, ConnectionController } from "@/rpc.generated.ts";
import { computedAsync, useAsyncState } from "@vueuse/core";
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
const authMethodId = ref("");
const baseUrl = ref("");
const fields = ref<Record<string, string | null>>({});

const urlIsValid = ref<boolean | null>(null);

const { state: availableConnections } = useAsyncState(() => ConnectionController.getAvailableConnections(), [], {
  onSuccess(data) {
    connectionId.value = data![0].id;
  },
});

const availableMethods = computedAsync(async () => {
  if (!connectionId.value) return null;

  try {
    return await ConnectionController.getConnectionAuthenticationMethods(connectionId.value);
  } catch (e) {
    console.warn("failed to get available connection methods", e);
    return null;
  }
});
watch(availableMethods, (methods) => (authMethodId.value = methods?.[0].id ?? ""));

const chosenAuthMethod = computed(() => availableMethods.value?.find((m) => m.id == authMethodId.value));
watch(chosenAuthMethod, (method) => {
  if (method) fields.value = Object.fromEntries(method.fields.map((f) => [f.id, ""]));
});

function fieldKindToInputType(fieldType: AuthenticationFieldKind) {
  switch (fieldType) {
    case AuthenticationFieldKind.Password:
      return "password";
    case AuthenticationFieldKind.Number:
      return "number";
    default:
      return "text";
  }
}

ConnectionController.checkSavedAuth()
  .then((baseUrl) => {
    if (baseUrl) {
      router.replace(typeof redirect === "string" ? redirect : "/");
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
    await ConnectionController.logIn(connectionId.value, baseUrl.value, authMethodId.value, fields.value);

    router.replace({ name: "dashboard" });
  } catch (e: any) {
    error.value = e.message;
  } finally {
    isLoading.value = false;
  }
}
</script>
