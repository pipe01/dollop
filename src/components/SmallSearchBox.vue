<template>
  <div class="relative h-8 text-white/65">
    <label
      class="absolute z-1 flex size-8 items-center justify-center rounded-full"
      :class="
        isShown
          ? 'cursor-text'
          : 'cursor-pointer hover:bg-white/10 hover:text-white/80'
      "
      @click="isShown = true"
      :for="id"
    >
      <FontAwesomeIcon :icon="faSearch" />
    </label>

    <div
      v-if="isShown"
      class="animate-appear-right h-full rounded-md bg-[#2a2a2a] ps-8"
    >
      <div class="grid h-full w-38 grid-cols-[1fr_auto]">
        <input
          class="h-full min-w-0 text-sm outline-none"
          v-model="input"
          :id="id"
          @blur="onBlur"
          @keydown="onKeyDown"
        />

        <button class="me-2 cursor-pointer" @click="onCancel">
          <FontAwesomeIcon :icon="faX" size="sm" />
        </button>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, watch } from "vue";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faSearch } from "@fortawesome/free-solid-svg-icons/faSearch";
import { faX } from "@fortawesome/free-solid-svg-icons/faX";

const id = "search" + Math.round(Math.random() * 1000);

const emit = defineEmits<{
  (ev: "input", input: string): void;
}>();

const isShown = defineModel<boolean>("show", { default: false });

const input = ref("");

watch(input, (v) => emit("input", v));

function onBlur() {
  if (input.value == "") {
    isShown.value = false;
  }
}

function onCancel() {
  input.value = "";
  isShown.value = false;
}

function onKeyDown(e: KeyboardEvent) {
  if (e.key === "Escape") {
    onCancel();
  }
}
</script>
