import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

const proxy = {
  "/api": {
    target: process.env.ORCHESTRATOR_API_URL ?? "http://localhost:5000",
    changeOrigin: true,
  },
};

const serverOnly = ["**/AppHost/**", "**/backend/**", "**/migration scripts/**", "**/src/server/**", "**/server.ts"];

export default defineConfig({
  plugins: [react()],
  server: {
    host: "127.0.0.1",
    port: Number(process.env.PORT ?? 5173),
    strictPort: true,
    watch: { ignored: serverOnly },
    fs: { deny: [".env", ".env.*", "*.{crt,pem}", "**/.git/**", ...serverOnly] },
    proxy,
  },
  preview: { host: "127.0.0.1", proxy },
});
