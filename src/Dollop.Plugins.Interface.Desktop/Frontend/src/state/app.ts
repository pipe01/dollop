import type { Album, PlayerState, Playlist } from "@/rpc.generated";
import { defineStore } from "pinia";

export const useAppStore = defineStore("app", {
  state() {
    return {
      baseUrl: "",
      playerState: null as PlayerState | null,
      playerPosition: { time: 0, updatedAt: 0 },
      currentContext: null as Playlist | Album | null,
    };
  },
  actions: {
    getItemArtUrl(item: { libraryID: string; image_tag?: string | null }, maxSize?: number) {
      const query = new URLSearchParams();
      if (item.image_tag) query.set("tag", item.image_tag);

      if (maxSize) {
        query.set("maxWidth", String(maxSize));
        query.set("maxHeight", String(maxSize));
      }

      return `${this.baseUrl}/Items/${item.libraryID}/Images/Primary?${query}`;
    },
  },
});
