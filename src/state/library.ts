import { defineStore } from "pinia";
import { getItems } from "../generated/commands";
import { useAppStore } from "./app";

export type Album = {
    id: string,
    name: string,
    artist: string,
    artUrl: string,
    year: number | null,
    totalSeconds: number,
    songCount: number,
}

export type Song = {
    id: string,
    title: string,
    album: Album,
    duration: number,
}

export const useLibraryStore = defineStore("library", {
    state() {
        return {
            isLoaded: false,
            albums: new Map<string, Album>(),
            albumSongs: new Map<string, Song[]>(),
        }
    },
    actions: {
        async load() {
            const appStore = useAppStore();

            const response = await getItems(["MusicAlbum"], null);
            if (!response.Items)
                throw new Error("Invalid items response");

            this.albums = new Map<string, Album>(response.Items.map(i => [i.Id!, {
                id: i.Id!,
                name: i.Name!,
                artist: i.Artists!.join(", "),
                artUrl: `${appStore.baseUrl}/Items/${i.Id}/Images/Primary?tag=${i.ImageTags?.Primary}`,
                year: i.ProductionYear ?? null,
                totalSeconds: (i.RunTimeTicks ?? 0) / 10_000_000,
                songCount: i.ChildCount ?? 0,
            }]));

            this.isLoaded = true;
        },
        async getAlbumSongs(album: Album): Promise<Song[]> {
            if (this.albumSongs.has(album.id))
                return this.albumSongs.get(album.id)!;

                const resp = await getItems(["Audio"], [album.id]);

                resp.Items?.sort((a, b) => (a.IndexNumber ?? 0) - (b.IndexNumber ?? 0));
                const songs = resp.Items!.map<Song>((i) => ({
                    id: i.Id!,
                    title: i.Name!,
                    album,
                    duration: (i.RunTimeTicks ?? 0) / 10_000_000,
                }));
                this.albumSongs.set(album.id, songs);

                return songs;
        }
    },
})
