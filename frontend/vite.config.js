import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// The API runs on http://localhost:5208 in development (see backend launchSettings.json).
// Proxying keeps the browser on one origin, so the admin cookie (SameSite=Strict) just works.
const API = process.env.VITE_API_PROXY ?? 'http://localhost:5208'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': API,
      '/uploads': API,
      '/sitemap.xml': API,
      '/health': API,
    },
  },
  build: {
    // Production: the ASP.NET Core API serves the built site from its wwwroot folder.
    outDir: '../backend/AradhyaMotor.Api/wwwroot',
    emptyOutDir: true,
  },
})
