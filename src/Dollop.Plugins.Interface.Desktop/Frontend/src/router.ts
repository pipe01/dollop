import { createRouter, createWebHistory } from "vue-router";
import { routes, handleHotUpdate } from "vue-router/auto-routes";
import { useFinderStore } from "./state/finder";

export const router = createRouter({
  history: createWebHistory(),
  routes,
});

router.beforeEach((to) => {
  const finder = useFinderStore();

  if (to.meta.requiresFinder && !finder.isConnected) {
    console.log("Route requires finder, redirecting to finder setup");
    return { name: "/(dashboard)/find/", query: { redirect: to.fullPath } };
  }
});

if (import.meta.hot) {
  handleHotUpdate(router);
}
