<template>
  <div class="group relative block min-w-0 cursor-pointer rounded-lg p-3">
    <!-- Background hover highlight -->
    <div
      class="absolute inset-3 rounded-lg transition-[background-color,inset] duration-200 ease-[cubic-bezier(0.3,0,0,1)] group-hover:inset-0 group-hover:group-not-active:bg-white/5 group-active:bg-black"
    />

    <div class="relative flex flex-col">
      <div class="relative mb-3 aspect-square">
        <FallbackImage :src="image.full" class="size-full rounded-md" />

        <slot name="addon" />
        <div
          class="absolute right-2 bottom-0 transition-[opacity,bottom] duration-300 not-group-hover:opacity-0 group-hover:bottom-2"
        >
          <slot name="button">
            <BrandedButton @click.prevent="$emit('buttonClicked')">
              <slot name="icon" />
            </BrandedButton>
          </slot>
        </div>
      </div>

      <span class="truncate font-medium hover:underline" :title="name">{{ name }}</span>
      <span class="truncate text-sm text-white/75">
        <slot name="subtitle">{{ subtitle }}</slot>
      </span>
    </div>
  </div>
</template>

<script setup lang="ts">
import FallbackImage from "../FallbackImage.vue";
import BrandedButton from "../BrandedButton.vue";
import type { ImageSet } from "@/rpc.generated.ts";

defineEmits<{
  (ev: "buttonClicked"): void;
}>();

defineSlots<{
  subtitle(): any;
  icon(): any;
  addon(): any;
  button(): any;
}>();

defineProps<{
  name: string;
  subtitle?: string;
  image: ImageSet;
}>();
</script>
