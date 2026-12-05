<template>
  <div
    class="bg-surface-deep group has-focus:bg-surface-raised hover:bg-surface-raised relative flex items-center rounded-full outline-2 outline-transparent transition-colors duration-400 has-focus:outline-white"
  >
    <input
      ref="input"
      type="text"
      class="peer absolute inset-0 rounded-full px-12 py-2 outline-0 placeholder:text-white/70"
      placeholder="What do you want to play?"
      v-model="query"
      @focus="onFocusInput"
      @blur="isFocused = false"
    />
    <Search
      :width="29"
      :height="29"
      class="ms-3 text-white/50 transition-colors duration-400 group-hover:text-white peer-focus:text-white"
    />

    <div v-if="isOpen" class="bg-surface-raised absolute inset-x-0 top-full z-5 mt-1 h-100 rounded-lg" ref="menu"></div>
  </div>
</template>

<script setup lang="ts">
import { ref, useTemplateRef, watch } from "vue";
import { Search } from "@boxicons/vue";
import { onClickOutside } from "@vueuse/core";

const menuEl = useTemplateRef("menu");
const inputEl = useTemplateRef("input");

const isOpen = ref(false);
const isFocused = ref(false);

const query = ref("");

function onFocusInput() {
  isFocused.value = true;

  if (query.value) isOpen.value = true;
}

watch(query, () => (isOpen.value ||= isFocused.value));

onClickOutside(menuEl, () => (isOpen.value = false), { ignore: [inputEl] });
</script>
