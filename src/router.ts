import { createMemoryHistory, createRouter, RouteRecordRaw } from 'vue-router'

const routes: RouteRecordRaw[] = [
    { path: '/', name: "setup", component: () => import("@/views/Setup.vue") },
    {
        path: '/home',
        name: "home",
        component: () => import("@/views/Home.vue"),
        children: [
            { path: "", name: "dashboard", component: () => import("@/views/home/Dashboard.vue") },
            { path: "album/:id", name: "album", component: () => import("@/views/home/Album.vue"), props: true },
        ]
    },
]

export const router = createRouter({
    history: createMemoryHistory(),
    routes,
});
