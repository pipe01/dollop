import { Album } from "@/generated/types";
import { defineStore } from "pinia";

export const useAppStore = defineStore("app", {
    state() {
        return {
            baseUrl: "",
        }
    },
    actions: {
        getAlbumArtUrl(album: Album) {
            return `${this.baseUrl}/Items/${album.id}/Images/Primary?tag=${album.image_tag}`;
        }
    }
});
