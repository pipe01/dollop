import { createRouter, createWebHistory, type RouteRecordRaw } from "vue-router";
import { ItemKind } from "./utils";

const routes: RouteRecordRaw[] = [
  { path: "/setup", name: "setup", component: () => import("@/views/Setup.vue") },
  {
    path: "/",
    name: "dashboard",
    component: () => import("@/views/Dashboard.vue"),
    children: [
      { path: "", name: "home", component: () => import("@/views/dashboard/Home.vue") },
      {
        path: "Album/:id",
        name: "album",
        component: () => import("@/views/dashboard/Container.vue"),
        props: (r) => ({ id: r.params.id, kind: ItemKind.Album }),
      },
      {
        path: "Playlist/:id",
        name: "playlist",
        component: () => import("@/views/dashboard/Container.vue"),
        props: (r) => ({ id: r.params.id, kind: ItemKind.Playlist }),
      },
      {
        path: "Artist/:id",
        name: "artist",
        component: () => import("@/views/dashboard/Artist.vue"),
        props: true,
      },
    ],
  },
];

export const router = createRouter({
  history: createWebHistory(),
  routes,
});
