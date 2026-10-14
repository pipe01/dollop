import { defineStore } from "pinia";
import { getItems } from "../generated/commands";

export type Album = {
    jellyfinId: string,
    name: string,
}

export const useLibraryStore = defineStore("library", {
    state() {
        return {
            isLoaded: false,
            albums: [] as Album[],
        }
    },
    actions: {
        async load() {
            // await new Promise(r => setTimeout(r, 2000));
            
            const response = await getItems(["MusicAlbum"]);
            if (!response.Items)
                throw new Error("Invalid items response");

            this.albums = response.Items.map(i => ({
                jellyfinId: i.Id!,
                name: i.Name!,
            }));

            this.isLoaded = true;
        }
    }
})