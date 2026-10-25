<template>
  <div class="pointer-events-none fixed inset-0 flex flex-col items-center justify-end gap-3 pb-24">
    <TransitionGroup name="toast">
      <component
        v-for="[id, toast] in toasts"
        :is="toast.link ? RouterLink : 'div'"
        :key="id"
        class="pointer-events-auto z-100 flex max-w-md items-center rounded-md p-3 text-center wrap-anywhere text-black will-change-[opacity_transform] select-text"
        :class="[toast.severity == 'info' ? 'bg-white' : toast.severity == 'error' ? 'bg-red-500' : '']"
        :to="toast.link"
      >
        <AlertCircle v-if="toast.severity == 'error'" class="me-2 shrink-0" pack="filled" size="sm" />
        <p>{{ toast.message }}</p>
      </component>
    </TransitionGroup>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { AlertCircle } from "@boxicons/vue";

import { emitter, Toast } from "@/events";
import { RouterLink } from "vue-router";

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

.toast-enter-from {
  opacity: 0;
  transform: translateY(10px);
}

.toast-leave-to {
  opacity: 0;
  transform: translateY(-10px);
}
</style>
