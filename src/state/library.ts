import { defineStore } from "pinia";
import { getItems } from "../generated/commands";
import { useAppStore } from "./app";

export type Album = {
    jellyfinId: string,
    name: string,
    artist: string,
    artUrl: string,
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
            const appStore = useAppStore();
            // await new Promise(r => setTimeout(r, 2000));

            const response = await getItems(["MusicAlbum"]);
            if (!response.Items)
                throw new Error("Invalid items response");

            console.log(response.Items[0]);

            this.albums = response.Items.map(i => ({
                jellyfinId: i.Id!,
                name: i.Name!,
                artist: i.Artists!.join(", "),
                artUrl: `${appStore.baseUrl}/Items/${i.Id}/Images/Primary?tag=${i.ImageTags?.Primary}`,
            }));

            this.isLoaded = true;
        }
    }
})
