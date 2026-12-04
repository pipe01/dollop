<template>
  <AlertDialogRoot :open="!!pendingConfirm" @update:open="(open) => !open && settleConfirm(false)" v-slot="{ close }">
    <AlertDialogPortal>
      <AlertDialogOverlay class="fixed inset-0 z-30 bg-black/70" />
      <AlertDialogContent
        v-if="pendingConfirm"
        class="animate-appear-down fixed inset-0 z-31 grid items-center justify-center"
      >
        <div class="w-90 rounded-lg bg-white p-6 text-black">
          <AlertDialogTitle class="mb-2 text-2xl font-semibold">{{ pendingConfirm.title }}</AlertDialogTitle>

          <template v-if="pendingConfirm.body">
            <p v-if="typeof pendingConfirm.body === 'string'" class="text-sm">{{ pendingConfirm.body }}</p>
            <component v-else :is="pendingConfirm.body" />
          </template>

          <div class="mt-6 flex justify-end gap-3">
            <AlertDialogCancel class="cursor-pointer py-1 font-bold outline-0 hover:not-active:scale-103">
              {{ pendingConfirm.cancelLabel ?? "Cancel" }}
            </AlertDialogCancel>

            <button
              class="cursor-pointer rounded-full px-7 py-2 font-bold text-white hover:not-active:scale-103"
              :class="pendingConfirm.danger ? 'bg-red-600 active:bg-red-800' : 'bg-brand-600 active:bg-brand-800'"
              @click="
                () => {
                  settleConfirm(true);
                  close();
                }
              "
            >
              {{ pendingConfirm.confirmLabel ?? "Confirm" }}
            </button>
          </div>
        </div>
      </AlertDialogContent>
    </AlertDialogPortal>
  </AlertDialogRoot>
</template>

<script setup lang="ts">
import {
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogOverlay,
  AlertDialogPortal,
  AlertDialogRoot,
  AlertDialogTitle,
} from "reka-ui";

import { pendingConfirm, settleConfirm } from "@/dialogs";
</script>
