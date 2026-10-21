<script setup lang="ts">
import { playerAction } from "@/generated/commands";
</script>

<template>
  <div>
    <h1>Dashboard</h1>
    <router-link :to="{ name: 'album', params: { id: 'asdasd' } }">Invalid album</router-link>
    <hr />
    <button @click="playerAction('Stop')">Stop</button>
  </div>
</template>
