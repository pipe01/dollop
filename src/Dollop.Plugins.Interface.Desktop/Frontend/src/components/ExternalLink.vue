<template>
  <a v-if="href" :href @click.prevent="onClick">
    <slot />
  </a>
  <span v-else>
    <slot />
  </span>
</template>

<script setup lang="ts">
import { SystemController } from "@/rpc.generated";

const props = defineProps<{
  href: string | null | undefined;
}>();

function onClick() {
  if (props.href)
    SystemController.openUrl(props.href);
}
</script>
