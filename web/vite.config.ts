import path from 'node:path'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

const apiUrl = process.env.BASICCRM_API_URL ?? 'http://localhost:5080'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: { '@': path.resolve(import.meta.dirname, './src') },
  },
  server: {
    port: 5173,
    proxy: {
      '/api': apiUrl,
      '/mcp': apiUrl,
    },
  },
  build: {
    outDir: '../src/BasicCrm.Host/wwwroot',
    emptyOutDir: true,
  },
})
