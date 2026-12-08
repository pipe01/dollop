<template>
  <div v-if="!isLoading && !details" class="flex h-full flex-col items-center justify-center">
    <AlertCircle size="xl" />
    <h1 class="mt-6 text-3xl font-bold">Couldn't find that album</h1>
  </div>
  <ScrollingContainer v-else class="pb-30">
    <ContainerHeader :image="album?.images.full ?? album?.images.thumbnail" :loading="isLoading || !details">
      <template #eyebrow v-if="details">
        {{ [details.album.albumType, ...details.secondaryTypes].join(" • ") }}
      </template>

      <template #title>
        <ItemContextMenu v-if="album" :target="{ kind: 'foundAlbum', album }">
          <span>{{ album.title }}</span>
        </ItemContextMenu>
        <span v-if="details?.disambiguation" class="ms-3 align-middle text-2xl font-semibold opacity-60">
          ({{ details.disambiguation }})
        </span>
      </template>

      <template #subtitle v-if="details">
        <router-link
          v-if="details.artist"
          :to="{ name: '/(dashboard)/find/artist/[id]', params: { id: details.artist.id } }"
          class="font-bold hover:underline"
        >
          {{ details.artist.name }}
        </router-link>
        <span class="font-semibold opacity-70">
          <template v-if="details.album.releaseYear"> • {{ details.album.releaseYear }}</template>
          • {{ details.trackCount }} song{{ details.trackCount === 1 ? "" : "s"
          }}<template v-if="details.duration">, {{ formatDuration(details.duration) }}</template>
        </span>
      </template>

      <template #actions v-if="details && album">
        <TextTooltip :text="album.isMonitored ? 'Unmonitor album' : 'Monitor album'" as-child>
          <BrandedButton big @click="toggleMonitored">
            <BookmarkMinus v-if="album.isMonitored" class="text-black" size="md" />
            <Bookmark v-else class="text-black" size="md" />
          </BrandedButton>
        </TextTooltip>

        <TextTooltip text="Search for downloads">
          <button
            class="mt-1 cursor-pointer text-white/70 transition duration-75 hover:not-active:scale-105 hover:not-active:text-white"
            aria-label="Search for downloads"
            :disabled="searching"
            @click="search"
          >
            <Search size="md" />
          </button>
        </TextTooltip>

        <TextTooltip
          v-if="details.externalUrl"
          :text="`Open in ${finder.details?.name}`"
          class="cursor-pointer text-white/70 transition duration-75 hover:not-active:scale-105 hover:not-active:text-white"
        >
          <ExternalLink :href="details.externalUrl">
            <ArrowOutUpRightSquare size="md" />
          </ExternalLink>
        </TextTooltip>

        <TextTooltip
          v-if="details.album.libraryId"
          text="Open in Your Library"
          class="cursor-pointer text-white/70 transition duration-75 hover:not-active:scale-105 hover:not-active:text-white"
        >
          <router-link :to="{ name: 'album', params: { id: details.album.libraryId } }">
            <AlbumCovers size="md" />
          </router-link>
        </TextTooltip>
        <TextTooltip v-else text="Not in Your Library" class="cursor-not-allowed text-white/20" disabled>
          <AlbumCovers size="md" />
        </TextTooltip>

        <ItemContextMenu
          :target="{ kind: 'foundAlbum', album }"
          open-on-click
          class="cursor-pointer text-white/70 transition duration-75 hover:not-active:scale-105 hover:not-active:text-white"
        >
          <button aria-label="Show options">
            <DotsHorizontalRounded size="md" />
          </button>
        </ItemContextMenu>

        <TextTooltip v-if="album.isMonitored" text="Monitored" class="my-3">
          <span class="text-brand-500 flex items-center gap-1.5 self-center text-sm font-semibold">
            <Bookmark pack="filled" size="sm" />
          </span>
        </TextTooltip>
      </template>

      <div v-if="details" class="grid gap-10 xl:grid-cols-[minmax(0,1fr)_20rem]">
        <!-- Track list -->
        <section class="min-w-0">
          <div class="mb-2 grid h-8 grid-cols-[3em_1fr_auto_4em] border-b border-b-white/15 text-sm text-white/75">
            <div class="ps-3">#</div>
            <div>Title</div>
            <div class="pe-6">File</div>
            <div class="flex justify-end pe-4"><Clock size="xs" /></div>
          </div>

          <p v-if="details.tracks.length == 0" class="p-4 text-sm text-white/60">No tracks found for this album.</p>

          <template v-for="disc in discs" :key="disc.number">
            <div v-if="discs.length > 1" class="mt-4 mb-1 flex items-center gap-3 px-3 text-sm font-bold text-white/75">
              <Disc size="sm" />
              {{ disc.name ?? `${disc.format ?? "Disc"} ${disc.number}` }}
            </div>

            <div
              v-for="track in disc.tracks"
              :key="track.id"
              class="grid h-12 grid-cols-[3em_1fr_auto_4em] items-center rounded-md hover:bg-white/6"
              :class="{ 'text-white/50': !track.hasFile }"
            >
              <div class="ps-3 text-white/60 tabular-nums">{{ track.trackNumber }}</div>
              <div class="flex min-w-0 items-center gap-2">
                <span class="truncate" :class="{ 'text-white': track.hasFile }">{{ track.title }}</span>
                <TextTooltip v-if="track.isExplicit" text="Explicit">
                  <span class="rounded-xs bg-white/60 px-1 text-[0.6rem] leading-4 font-bold text-black">E</span>
                </TextTooltip>
              </div>
              <div class="pe-4 text-sm">
                <span v-if="track.hasFile" class="flex items-center gap-1 text-white/75">
                  {{ track.quality ?? "Downloaded" }}
                </span>
                <span v-else class="text-white/40">Missing</span>
              </div>
              <div class="pe-4 text-end text-sm text-white/60 tabular-nums">
                {{ track.duration ? formatDurationShort(track.duration) : "–" }}
              </div>
            </div>
          </template>
        </section>

        <!-- Details sidebar -->
        <aside class="flex flex-col gap-8">
          <section v-if="details.overview">
            <h2 class="mb-2 text-lg font-bold">About</h2>
            <p class="text-sm whitespace-pre-line text-white/75" :class="{ 'line-clamp-6': !overviewExpanded }">
              {{ details.overview }}
            </p>
            <button
              class="mt-1 cursor-pointer text-sm font-semibold text-white/60 hover:text-white hover:underline"
              @click="overviewExpanded = !overviewExpanded"
            >
              {{ overviewExpanded ? "Show less" : "Show more" }}
            </button>
          </section>

          <section>
            <h2 class="mb-3 text-lg font-bold">Details</h2>

            <div class="mb-4">
              <div class="mb-1 flex justify-between text-sm">
                <span class="text-white/75">Downloaded</span>
                <span class="tabular-nums">{{ details.trackFileCount }} / {{ details.trackCount }}</span>
              </div>
              <div class="h-1.5 overflow-hidden rounded-full bg-white/15">
                <div
                  class="bg-brand-500 h-full rounded-full"
                  :style="{
                    width: (details.trackCount ? (100 * details.trackFileCount) / details.trackCount : 0) + '%',
                  }"
                />
              </div>
            </div>

            <dl class="grid grid-cols-[auto_1fr] gap-x-4 gap-y-2 text-sm">
              <template v-for="row in detailRows" :key="row.label">
                <dt class="text-white/60">{{ row.label }}</dt>
                <dd class="text-end wrap-break-word">{{ row.value }}</dd>
              </template>
            </dl>

            <div v-if="details.genres.length" class="mt-4 flex flex-wrap gap-1.5">
              <span v-for="genre in details.genres" :key="genre" class="rounded-full bg-white/10 px-2.5 py-0.5 text-xs">
                {{ genre }}
              </span>
            </div>
          </section>

          <section v-if="details.releases.length">
            <h2 class="mb-3 text-lg font-bold">
              Releases <span class="text-sm font-normal text-white/50 tabular-nums">{{ details.releases.length }}</span>
            </h2>
            <ul class="flex flex-col gap-1">
              <li
                v-for="release in visibleReleases"
                :key="release.id"
                class="rounded-md px-3 py-2 text-sm"
                :class="release.isSelected ? 'bg-white/10' : 'hover:bg-white/6'"
              >
                <div class="flex items-center gap-2">
                  <span class="truncate font-semibold">{{ release.title }}</span>
                  <TextTooltip v-if="release.isSelected" :text="`Release tracked by ${finder.details?.name}`">
                    <Check size="xs" class="text-brand-500 shrink-0" />
                  </TextTooltip>
                </div>
                <p class="truncate text-white/60">
                  {{ releaseSummary(release) }}
                </p>
              </li>
            </ul>
            <button
              v-if="details.releases.length > releaseLimit"
              class="mt-1 cursor-pointer px-3 text-sm font-semibold text-white/60 hover:text-white hover:underline"
              @click="showAllReleases = !showAllReleases"
            >
              {{ showAllReleases ? "Show fewer" : `Show all ${details.releases.length}` }}
            </button>
          </section>

          <section v-if="details.links.length">
            <h2 class="mb-3 text-lg font-bold">Links</h2>
            <div class="flex flex-wrap gap-1.5">
              <ExternalLink
                v-for="link in details.links"
                :key="link.url"
                :href="link.url"
                class="rounded-full bg-white/10 px-3 py-1 text-xs font-semibold capitalize hover:bg-white/20"
              >
                {{ link.name }}
              </ExternalLink>
            </div>
          </section>
        </aside>
      </div>
    </ContainerHeader>
  </ScrollingContainer>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { useRoute } from "vue-router";
import { useAsyncState } from "@vueuse/core";
import {
  AlbumCovers,
  AlertCircle,
  ArrowOutUpRightSquare,
  Bookmark,
  BookmarkMinus,
  Check,
  Clock,
  Disc,
  DotsHorizontalRounded,
  Search,
} from "@boxicons/vue";

import ContainerHeader from "@/components/headers/ContainerHeader.vue";
import ScrollingContainer from "@/components/ScrollingContainer.vue";
import ItemContextMenu from "@/components/contextMenu/ItemContextMenu.vue";
import BrandedButton from "@/components/BrandedButton.vue";
import TextTooltip from "@/components/TextTooltip.vue";
import ExternalLink from "@/components/ExternalLink.vue";
import { FinderController, type FoundRelease, type FoundTrack } from "@/rpc.generated";
import { useEmitterOn } from "@/events";
import { formatDuration, formatDurationShort, toast } from "@/utils";
import { useFinderStore } from "@/state/finder";

definePage({
  meta: {
    requiresFinder: true,
  },
});

const route = useRoute("/(dashboard)/find/album/[id]");

const finder = useFinderStore();

const {
  state: details,
  isLoading,
  execute: reloadAlbum,
} = useAsyncState(() => FinderController.getAlbum(route.params.id), null, { resetOnExecute: false });

useEmitterOn("reload", () => reloadAlbum());

const album = computed(() => details.value?.album);

const discs = computed(() => {
  const d = details.value;
  if (!d) return [];

  const byNumber = new Map<number, FoundTrack[]>();
  for (const track of d.tracks) {
    if (!byNumber.has(track.mediumNumber)) byNumber.set(track.mediumNumber, []);
    byNumber.get(track.mediumNumber)!.push(track);
  }

  return [...byNumber.entries()]
    .sort(([a], [b]) => a - b)
    .map(([number, tracks]) => {
      const medium = d.media.find((m) => m.number == number);
      return { number, name: medium?.name, format: medium?.format, tracks };
    });
});

const selectedRelease = computed(() => details.value?.releases.find((r) => r.isSelected));

const detailRows = computed(() => {
  const d = details.value;
  if (!d) return [];

  const rows: { label: string; value: string }[] = [];
  const add = (label: string, value: string | null | undefined) => value && rows.push({ label, value });

  add("Released", d.releaseDate ? formatDate(d.releaseDate) : null);
  add("Type", [d.album.albumType, ...d.secondaryTypes].join(", "));
  add("Rating", d.rating != null ? `${d.rating.toFixed(1)} / 10 (${d.ratingVotes} votes)` : null);
  add("Size on disk", d.sizeOnDisk > 0 ? formatBytes(d.sizeOnDisk) : null);

  const release = selectedRelease.value;
  if (release) {
    add("Format", release.format);
    add("Label", release.labels.join(", "));
    add("Country", release.countries.join(", "));
  }

  return rows;
});

const releaseLimit = 5;
const showAllReleases = ref(false);
const visibleReleases = computed(() =>
  showAllReleases.value ? details.value!.releases : details.value!.releases.slice(0, releaseLimit),
);

const overviewExpanded = ref(false);

function releaseSummary(release: FoundRelease) {
  return [
    release.disambiguation,
    release.format,
    `${release.trackCount} track${release.trackCount == 1 ? "" : "s"}`,
    release.countries.join(", "),
    release.labels[0],
  ]
    .filter(Boolean)
    .join(" • ");
}

function formatDate(iso: string) {
  return new Date(iso + "T00:00:00").toLocaleDateString(undefined, { year: "numeric", month: "long", day: "numeric" });
}

function formatBytes(bytes: number) {
  const units = ["B", "KB", "MB", "GB", "TB"];
  let i = 0;
  while (bytes >= 1024 && i < units.length - 1) {
    bytes /= 1024;
    i++;
  }
  return `${bytes.toFixed(i == 0 ? 0 : 1)} ${units[i]}`;
}

async function toggleMonitored() {
  const a = album.value;
  if (!a) return;

  await FinderController.setAlbumsMonitored([a.id], !a.isMonitored);
  reloadAlbum();
}

const searching = ref(false);
async function search() {
  const a = album.value;
  if (!a) return;

  searching.value = true;
  try {
    await FinderController.searchAlbums([a.id]);
    toast(`Searching for ${a.title}`);
  } catch (e) {
    toast(`Couldn't start search: ${e}`, "error");
  } finally {
    searching.value = false;
  }
}
</script>
