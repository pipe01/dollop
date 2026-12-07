import type { Album, PlayerState, Playlist } from "@/rpc.generated";
import { defineStore } from "pinia";

export const useAppStore = defineStore("app", {
  state() {
    return {
      playerState: null as PlayerState | null,
      playerPosition: { time: 0, updatedAt: 0 },
      currentContext: null as Playlist | Album | null,
      hasFinder: false,
    };
  },
});
