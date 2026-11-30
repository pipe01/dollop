import { defineConfig } from "vite";
import vue from "@vitejs/plugin-vue";
import process from "node:process";
import path from "node:path";
import tailwindcss from "@tailwindcss/vite";
import vueRouter from "vue-router/vite";

const host = process.env.TAURI_DEV_HOST;

// https://vite.dev/config/
export default defineConfig({
  plugins: [vueRouter(), vue(), tailwindcss()],

  resolve: {
    alias: {
      "@": path.resolve(import.meta.dirname, "./src"),
      "@commands": path.resolve(
        import.meta.dirname,
        process.env.STUB_COMMANDS ? "./src/generated/commands_stub.ts" : "./src/generated/commands.ts",
      ),
    },
  },

  server: {
    port: 1420,
    strictPort: true,
    host: host || false,
    hmr: host
      ? {
          protocol: "ws",
          host,
          port: 1421,
        }
      : undefined,
  },
});
