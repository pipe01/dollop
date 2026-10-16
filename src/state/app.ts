import { GlobalItemId } from "@/generated/types";
import { defineStore } from "pinia";

export const useAppStore = defineStore("app", {
  state() {
    return {
      baseUrl: "",
    };
  },
  actions: {
    getItemArtUrl(album: { id: GlobalItemId, image_tag: string | null }) {
      return `${this.baseUrl}/Items/${album.id[1]}/Images/Primary?tag=${album.image_tag}`;
    },
  },
});
