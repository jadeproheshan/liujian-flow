import { defineConfig } from "vite";
import vue from "@vitejs/plugin-vue";
export default defineConfig({
  plugins: [vue()],
  build: { outDir: "../Backend/wwwroot", emptyOutDir: true },
  server: {
    proxy: {
      "/api": "http://127.0.0.1:5186",
      "/draw": "http://127.0.0.1:5186",
    },
  },
});
