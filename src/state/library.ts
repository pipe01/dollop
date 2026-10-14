import { defineStore } from "pinia";
import { getItems } from "../generated/commands";
import { useAppStore } from "./app";

export type Album = {
    jellyfinId: string,
    name: string,
    artist: string,
    artUrl: string,
    year: number | null,
    totalSeconds: number,
    songCount: number,
}

export const useLibraryStore = defineStore("library", {
    state() {
        return {
            isLoaded: false,
            albums: new Map<string, Album>(),
        }
    },
    actions: {
        async load() {
            const appStore = useAppStore();

            const response = await getItems(["MusicAlbum"], null);
            if (!response.Items)
                throw new Error("Invalid items response");

            this.albums = new Map<string, Album>(response.Items.map(i => [i.Id!, {
                jellyfinId: i.Id!,
                name: i.Name!,
                artist: i.Artists!.join(", "),
                artUrl: `${appStore.baseUrl}/Items/${i.Id}/Images/Primary?tag=${i.ImageTags?.Primary}`,
                year: i.ProductionYear ?? null,
                totalSeconds: (i.RunTimeTicks ?? 0) / 10_000_000,
                songCount: i.ChildCount ?? 0,
            }]));

            this.isLoaded = true;
        }
    }
})
