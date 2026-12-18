import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// Dev: `npm run dev` serves on http://localhost:5173 and forwards /api calls to the ASP.NET Core API.
// Build: `npm run build` writes the app into the API's wwwroot, so the API serves it on one URL.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      "/api": "http://localhost:5119"
    }
  },
  build: {
    outDir: "../src/CareCompanion.Api/wwwroot",
    emptyOutDir: true
  }
});
