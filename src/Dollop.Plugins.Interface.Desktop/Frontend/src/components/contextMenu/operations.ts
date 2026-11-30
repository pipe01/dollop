import { h } from "vue";

import { confirm } from "@/dialogs";
import { emitter } from "@/events";
import { reloadLibrary, toast, type SongContainer } from "@/utils";
import { LibraryController, PlayerController, SongQueueController, type Playlist, type Song } from "@/rpc.generated";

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

  // TODO: add songs to playlist
  // await libraryDoPlaylistAction(playlist.id, { AddSongs: songs.map((s) => s.id) });

  toast(`Added to ${playlist.title}`);
}

export async function createPlaylistFromSongs(songs: Song[]) {
  if (songs.length == 0) return;

  // const title = songs[0].title;
  // TODO: create playlist
  // const playlist = await libraryCreatePlaylist(
  //   title,
  //   songs.map((s) => s.id),
  // );

  // Emit reload event without clearing cache, which will only reload the playlists since the
  // backend clears that cache when creating a playlist
  emitter.emit("reload");

  // toast(`Created ${title}`, "info", { name: "playlist", params: { id: playlist.id } });
}

export async function removeSongsFromPlaylist(playlist: Playlist, songs: Song[]) {
  if (songs.length == 0) return;

  // TODO: remove songs from playlist
  // await libraryDoPlaylistAction(playlist.id, {
  //   RemoveSongs: songs.map((s) => s.playlist_item_id!),
  // });

  emitter.emit("removedFromPlaylist", { playlist, songs });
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
