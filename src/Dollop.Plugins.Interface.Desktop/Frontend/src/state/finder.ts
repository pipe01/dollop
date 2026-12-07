import { defineStore } from "pinia";

export const useFinderStore = defineStore("finder", {
  state() {
    return {
      isConnected: false,
    };
  },
});
