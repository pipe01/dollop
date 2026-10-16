<template>
  <div class="pointer-events-none fixed inset-0 flex flex-col items-center justify-end gap-3 pb-24">
    <TransitionGroup name="toast">
      <div
        v-for="[id, toast] in toasts"
        :key="id"
        class="pointer-events-auto flex max-w-md items-center rounded-md p-3 text-center wrap-anywhere text-black select-text"
        :class="[toast.severity == 'info' ? 'bg-white' : toast.severity == 'error' ? 'bg-red-500' : '']"
      >
        <FontAwesomeIcon v-if="toast.severity == 'error'" :icon="faCircleExclamation" class="me-2" />
        <p>{{ toast.message }}</p>
      </div>
    </TransitionGroup>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";

import { FontAwesomeIcon } from "@fortawesome/vue-fontawesome";
import { faCircleExclamation } from "@fortawesome/free-solid-svg-icons/faCircleExclamation";

import { emitter, Toast } from "@/events";

const toasts = ref<[number, Toast][]>([]);

emitter.on("toast", (t) => {
  toasts.value.push([Math.random(), t]);
  setTimeout(() => toasts.value.shift(), t.duration ?? 4000);
});
</script>

<style>
.toast-enter-active,
.toast-leave-active {
  transition: all 0.5s ease;
}

.toast-enter-from  {
  opacity: 0;
  transform: translateY(10px);
}

.toast-leave-to {
  opacity: 0;
  transform: translateY(-10px);
}
</style>
