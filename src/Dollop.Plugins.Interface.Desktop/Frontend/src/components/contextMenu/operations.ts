import { h } from "vue";

import { confirm } from "@/dialogs";
import { emitter } from "@/events";
import { reloadLibrary, toast, type SongContainer } from "@/utils";
import {
  LibraryController,
  PlayerController,
  SongQueueController,
  type Playlist,
  type PlaylistItem,
  type Song,
} from "@/rpc.generated";

export async function playContainer(container: SongContainer) {
  await PlayerController.playSong(container.id, 0);
}

export async function enqueueSongs(songs: Song[], { silent = false } = {}) {
  for (const song of songs) {
    await SongQueueController.enqueue(song.id);
  }

  if (!silent) toast("Added to queue");
}

export async function addSongsToPlaylist(playlist: Playlist, songs: Song[]) {
  if (songs.length == 0) return;

  await LibraryController.addPlaylistItems(
    playlist.id,
    songs.map((s) => s.id),
  );

  toast(`Added to ${playlist.title}`);
}

export async function createPlaylistFromSongs(songs: Song[]) {
  if (songs.length == 0) return;

  const title = songs[0].title;
  const playlistId = await LibraryController.createPlaylist(
    title,
    songs.map((s) => s.id),
  );

  // Emit reload event without clearing cache, which will only reload the playlists since the
  // backend clears that cache when creating a playlist
  emitter.emit("reload");

  toast(`Created ${title}`, "info", { name: "playlist", params: { id: playlistId } });
}

export async function removeSongsFromPlaylist(playlist: Playlist, items: PlaylistItem[]) {
  if (items.length == 0) return;

  await LibraryController.removePlaylistItems(
    playlist.id,
    items.map((i) => i.itemID),
  );

  emitter.emit("removedFromPlaylist", { playlist, items });
}

export async function deletePlaylist(playlist: Playlist) {
  const confirmed = await confirm({
    title: "Delete from Your Library?",
    body: () =>
      h("p", { class: "text-sm" }, ["This will delete ", h("b", playlist.title), " from ", h("b", "Your Library.")]),
    confirmLabel: "Delete",
    danger: true,
  });
  if (!confirmed) return;

  await LibraryController.deletePlaylists([playlist.id]);
  emitter.emit("deleted", playlist);

  await reloadLibrary();
}
