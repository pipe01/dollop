<template>
  <!-- MOCK: hardcoded data to sketch the discovery home layout. -->
  <ScrollingContainer>
    <div class="flex min-w-0 flex-col gap-10 py-6">
      <DownloadingList class="px-8" />

      <!-- New & upcoming -->
      <section>
        <SectionHeader title="New & upcoming from your artists" class="px-8" see-all />
        <div class="flex scrollbar-none gap-1 overflow-x-auto px-5">
          <div
            v-for="album in releases"
            :key="album.title"
            class="group w-48 shrink-0 cursor-pointer rounded-lg p-3 hover:bg-white/5"
          >
            <div class="relative mb-3">
              <FallbackImage :src="null" class="aspect-square size-full rounded-md" />
              <span
                class="absolute top-2 left-2 flex items-center gap-1 rounded-full px-2 py-0.5 text-xs font-semibold"
                :class="album.upcoming ? 'bg-black/70 text-white' : 'bg-brand-500 text-brand'"
              >
                <Calendar v-if="album.upcoming" :width="12" :height="12" />
                {{ album.date }}
              </span>
              <AddBadge :in-library="album.inLibrary" />
            </div>
            <p class="truncate font-medium">{{ album.title }}</p>
            <p class="truncate text-sm text-white/75">{{ album.artist }}</p>
          </div>
        </div>
      </section>

      <!-- Similar artists -->
      <section>
        <SectionHeader title="Because you listen to Radiohead" class="px-8" see-all />
        <div class="flex scrollbar-none gap-1 overflow-x-auto px-5">
          <div
            v-for="artist in similar"
            :key="artist.name"
            class="group w-44 shrink-0 cursor-pointer rounded-lg p-3 hover:bg-white/5"
          >
            <div class="relative mb-3">
              <FallbackImage :src="null" class="aspect-square size-full rounded-full" />
              <AddBadge :in-library="false" />
            </div>
            <p class="truncate text-center font-medium">{{ artist.name }}</p>
            <p class="truncate text-center text-sm text-white/75">{{ artist.reason }}</p>
          </div>
        </div>
      </section>

      <!-- Complete your collection -->
      <section>
        <SectionHeader title="Complete your collection" class="px-8" see-all />
        <div class="flex scrollbar-none gap-1 overflow-x-auto px-5">
          <div
            v-for="c in collections"
            :key="c.artist"
            class="w-72 shrink-0 cursor-pointer rounded-lg p-3 hover:bg-white/5"
          >
            <div class="mb-3 flex items-center gap-3">
              <FallbackImage :src="null" :width="48" :height="48" class="rounded-full" />
              <div class="min-w-0">
                <p class="truncate font-medium">{{ c.artist }}</p>
                <p class="text-sm text-white/75">{{ c.owned }} of {{ c.total }} albums</p>
              </div>
            </div>
            <div class="mb-3 flex h-1.5 gap-0.5">
              <div
                v-for="i in c.total"
                :key="i"
                class="flex-1 rounded-full"
                :class="i <= c.owned ? 'bg-brand-500' : 'bg-white/15'"
              />
            </div>
            <div class="flex gap-2">
              <FallbackImage
                v-for="m in c.missing"
                :key="m"
                :src="null"
                :width="56"
                :height="56"
                class="rounded-sm"
                :title="m"
              />
            </div>
          </div>
        </div>
      </section>

      <!-- Missing -->
      <section class="px-8">
        <SectionHeader title="Wanted" :count="missing.length" see-all />
        <div class="grid grid-cols-[repeat(auto-fill,minmax(20rem,1fr))] gap-1">
          <div
            v-for="m in missing"
            :key="m.title"
            class="group grid grid-cols-[auto_1fr_auto] items-center gap-3 rounded-md p-2 hover:bg-white/6"
          >
            <FallbackImage :src="null" :width="48" :height="48" class="rounded-md" />
            <div class="flex min-w-0 flex-col">
              <p class="truncate text-sm font-semibold">{{ m.title }}</p>
              <p class="truncate text-sm text-white/75">{{ m.artist }} • {{ m.year }}</p>
            </div>
            <button
              class="rounded-full border border-white/30 px-3 py-1 text-xs font-semibold not-group-hover:invisible hover:border-white"
            >
              Search now
            </button>
          </div>
        </div>
      </section>
    </div>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { defineComponent, h } from "vue";
import { Calendar, CheckCircle, Plus } from "@boxicons/vue";

import FallbackImage from "@/components/FallbackImage.vue";
import ScrollingContainer from "@/components/ScrollingContainer.vue";
import SectionHeader from "@/components/SectionHeader.vue";
import DownloadingList from "@/components/DownloadingList.vue";

definePage({
  meta: {
    requiresFinder: true,
  },
});

const AddBadge = defineComponent({
  props: { inLibrary: Boolean },
  setup: (props) => () =>
    props.inLibrary
      ? h("div", { class: "absolute right-2 bottom-2" }, h(CheckCircle, { pack: "filled", class: "text-brand-600" }))
      : h(
          "button",
          {
            class:
              "absolute right-2 bottom-0 grid size-10 place-items-center rounded-full bg-white text-black shadow-lg transition-[opacity,bottom] duration-300 not-group-hover:opacity-0 group-hover:bottom-2 hover:scale-105",
            title: "Add to library",
          },
          h(Plus, { width: 24, height: 24 }),
        ),
});

const releases = [
  { title: "Wall of Eyes", artist: "The Smile", date: "Out now", upcoming: false, inLibrary: true },
  { title: "Cutouts", artist: "The Smile", date: "Out now", upcoming: false, inLibrary: false },
  { title: "Tides of a Teardrop", artist: "Mount Kimbie", date: "Dec 12", upcoming: true, inLibrary: false },
  { title: "Hyperdrama", artist: "Justice", date: "Dec 19", upcoming: true, inLibrary: false },
  { title: "Glory", artist: "Perfume Genius", date: "Jan 9", upcoming: true, inLibrary: false },
  { title: "Tanz", artist: "Caribou", date: "Jan 23", upcoming: true, inLibrary: false },
  { title: "Untitled", artist: "Portishead", date: "Feb 6", upcoming: true, inLibrary: false },
];

const similar = [
  { name: "Thom Yorke", reason: "Member of Radiohead" },
  { name: "Portishead", reason: "Similar artist" },
  { name: "Atoms for Peace", reason: "Similar artist" },
  { name: "Sigur Rós", reason: "Similar artist" },
  { name: "Mogwai", reason: "Similar artist" },
  { name: "Björk", reason: "Similar artist" },
  { name: "Boards of Canada", reason: "Similar artist" },
];

const collections = [
  { artist: "Radiohead", owned: 6, total: 9, missing: ["Pablo Honey", "The King of Limbs", "A Moon Shaped Pool"] },
  { artist: "Massive Attack", owned: 2, total: 5, missing: ["Protection", "Heligoland", "100th Window"] },
  { artist: "Bonobo", owned: 4, total: 7, missing: ["Animal Magic", "Dial 'M' for Monkey", "Fragments"] },
  { artist: "Air", owned: 1, total: 6, missing: ["Talkie Walkie", "10 000 Hz Legend", "Pocket Symphony"] },
];

const missing = [
  { title: "In Rainbows Disk 2", artist: "Radiohead", year: 2007 },
  { title: "Mezzanine (Remastered)", artist: "Massive Attack", year: 2019 },
  { title: "Moon Safari", artist: "Air", year: 1998 },
  { title: "Black Sands", artist: "Bonobo", year: 2010 },
  { title: "Selected Ambient Works 85-92", artist: "Aphex Twin", year: 1992 },
  { title: "Dummy", artist: "Portishead", year: 1994 },
];
</script>
