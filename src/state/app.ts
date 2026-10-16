import { GlobalItemId } from "@/generated/types";
import { defineStore } from "pinia";

export const useAppStore = defineStore("app", {
  state() {
    return {
      baseUrl: "",
    };
  },
  actions: {
    getItemArtUrl(item: { id: GlobalItemId; image_tag?: string | null }) {
      return `${this.baseUrl}/Items/${item.id[1]}/Images/Primary?tag=${item.image_tag}`;
    },
  },
});
