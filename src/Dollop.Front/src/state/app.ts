import type { GlobalItemId, State } from "@/generated/types";
import { defineStore } from "pinia";

export const useAppStore = defineStore("app", {
  state() {
    return {
      baseUrl: "",
      playerState: null as State | null,
    };
  },
  actions: {
    getItemArtUrl(item: { id: GlobalItemId; image_tag?: string | null }, maxSize?: number) {
      const query = new URLSearchParams();
      if (item.image_tag) query.set("tag", item.image_tag);

      if (maxSize) {
        query.set("maxWidth", String(maxSize));
        query.set("maxHeight", String(maxSize));
      }

      return `${this.baseUrl}/Items/${item.id[1]}/Images/Primary?${query}`;
    },
  },
});
