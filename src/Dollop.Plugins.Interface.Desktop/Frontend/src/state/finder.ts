import type { FinderDetails } from "@/rpc.generated";
import { defineStore } from "pinia";

export const useFinderStore = defineStore("finder", {
  state() {
    return {
      details: null as (FinderDetails | null),
    };
  },
  getters: {
    isConnected: (state) => !!state.details,
  }
});
