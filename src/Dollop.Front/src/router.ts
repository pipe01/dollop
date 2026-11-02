import { createRouter, createWebHistory, type RouteRecordRaw } from "vue-router";
import type { ItemKind } from "./generated/types";

const routes: RouteRecordRaw[] = [
  { path: "/", name: "setup", component: () => import("@/views/Setup.vue") },
  {
    path: "/home",
    name: "home",
    component: () => import("@/views/Home.vue"),
    children: [
      { path: "", name: "dashboard", component: () => import("@/views/home/Dashboard.vue") },
      { path: "discover", name: "discover", component: () => import("@/views/home/Discover.vue") },
      {
        path: "Album/:id",
        name: "album",
        component: () => import("@/views/home/Container.vue"),
        props: (r) => ({ id: r.params.id, kind: "Album" satisfies ItemKind }),
      },
      {
        path: "Playlist/:id",
        name: "playlist",
        component: () => import("@/views/home/Container.vue"),
        props: (r) => ({ id: r.params.id, kind: "Playlist" satisfies ItemKind }),
      },
    ],
  },
];

export const router = createRouter({
  history: createWebHistory(),
  routes,
});
